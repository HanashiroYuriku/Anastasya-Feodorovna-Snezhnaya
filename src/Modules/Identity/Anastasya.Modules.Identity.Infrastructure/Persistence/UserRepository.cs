using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Modules.Identity.Infrastructure.Persistence.Configurations;
using Anastasya.Shared.Domain.Results;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Anastasya.Modules.Identity.Infrastructure.Persistence;

internal sealed class UserRepository : IUserRepository
{
    private readonly IdentityDbContext _context;

    public UserRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _context.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> FindByIdForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        LoadLockedAsync(id, cancellationToken);

    public async Task<User?> FindByEmailForUpdateAsync(Email email, CancellationToken cancellationToken) =>
        await LoadLockedAsync(
            await _context.Users
                .Where(u => u.Email == email)
                .Select(u => (Guid?)u.Id)
                .SingleOrDefaultAsync(cancellationToken),
            cancellationToken);

    public async Task<User?> FindByRefreshTokenForUpdateAsync(string tokenHash, CancellationToken cancellationToken) =>
        await LoadLockedAsync(
            await _context.Users
                .Where(u => u.RefreshTokens.Any(t => t.TokenHash == tokenHash))
                .Select(u => (Guid?)u.Id)
                .SingleOrDefaultAsync(cancellationToken),
            cancellationToken);

    public async Task<Result> AddAsync(User user, CancellationToken cancellationToken)
    {
        _context.Users.Add(user);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: UserConfiguration.EmailIndex,
        })
        {
            // Leaving this to the index is the only check that also holds for two registrations at the same moment
            return UserErrors.EmailTaken;
        }
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);

        if (_context.Database.CurrentTransaction is { } transaction)
        {
            await transaction.CommitAsync(cancellationToken);
            await transaction.DisposeAsync();
        }
    }

    // If the request ends without saving, disposing the DbContext rolls back and releases the lock
    private async Task<User?> LoadLockedAsync(Guid? id, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            return null;
        }

        if (_context.Database.CurrentTransaction is null)
        {
            await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        await _context.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM identity.users WHERE id = {id} FOR UPDATE",
            cancellationToken);

        // A separate query on purpose: only a statement that starts after the lock is granted is sure to see
        // the refresh tokens written by the request that held it before
        return await _context.Users
            .Include(u => u.RefreshTokens)
            .SingleOrDefaultAsync(u => u.Id == id, cancellationToken);
    }
}
