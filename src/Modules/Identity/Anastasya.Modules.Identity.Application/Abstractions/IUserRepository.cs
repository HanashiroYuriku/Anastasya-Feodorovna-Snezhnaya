using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Shared.Application.Paging;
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

    void Remove(User user);

    Task<PagedList<User>> ListAsync(PageRequest page, CancellationToken cancellationToken);

    // Call before loading the user to demote or delete, and hold until SaveChangesAsync. Otherwise the last two
    // admins could be removed at the same moment, each request seeing the other admin
    Task LockAdminChangesAsync(CancellationToken cancellationToken);

    Task<bool> OtherAdminExistsAsync(Guid userId, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
