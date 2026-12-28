using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Commands;

namespace Anastasya.Modules.Identity.Application.Admin;

public sealed record DeleteUserCommand(Guid UserId) : ICommand<Result>;

public sealed class DeleteUserHandler : ICommandHandler<DeleteUserCommand, Result>
{
    private readonly IUserRepository _users;

    public DeleteUserHandler(IUserRepository users)
    {
        _users = users;
    }

    public async Task<Result> Handle(DeleteUserCommand command, CancellationToken cancellationToken)
    {
        await _users.LockAdminChangesAsync(cancellationToken);
        if (await _users.FindByIdForUpdateAsync(command.UserId, cancellationToken) is not { } user)
        {
            return UserErrors.NotFound;
        }

        var allowed = user.CheckCanBeDeleted(await _users.OtherAdminExistsAsync(user.Id, cancellationToken));
        if (allowed.IsSuccess)
        {
            _users.Remove(user);
            await _users.SaveChangesAsync(cancellationToken);
        }

        return allowed;
    }
}
