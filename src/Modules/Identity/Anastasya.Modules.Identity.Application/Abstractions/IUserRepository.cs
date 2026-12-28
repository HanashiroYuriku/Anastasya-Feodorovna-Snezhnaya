using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Shared.Domain.Results;

namespace Anastasya.Modules.Identity.Application.Abstractions;

// Deleted users are never returned.
// The ForUpdate methods lock the user until SaveChangesAsync, so parallel requests for one user run one after
// another. Without the lock, parallel logins could slip past the failed login limit
public interface IUserRepository
{
    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<User?> FindByIdForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task<User?> FindByEmailForUpdateAsync(Email email, CancellationToken cancellationToken);

    Task<User?> FindByRefreshTokenForUpdateAsync(string tokenHash, CancellationToken cancellationToken);

    // Saves right away. Fails with EmailTaken if the address is in use
    Task<Result> AddAsync(User user, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
