using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Commands;
using FluentValidation;

namespace Anastasya.Modules.Identity.Application.Admin;

public sealed record ChangeRoleCommand(Guid UserId, string Role) : ICommand<Result>;

internal sealed class ChangeRoleValidator : AbstractValidator<ChangeRoleCommand>
{
    public ChangeRoleValidator()
    {
        RuleFor(c => c.Role)
            .NotEmpty()
            .IsEnumName(typeof(Role), caseSensitive: false)
            .WithMessage($"The role must be one of: {string.Join(", ", Enum.GetNames<Role>())}.");
    }
}

public sealed class ChangeRoleHandler : ICommandHandler<ChangeRoleCommand, Result>
{
    private readonly IUserRepository _users;

    public ChangeRoleHandler(IUserRepository users)
    {
        _users = users;
    }

    public async Task<Result> Handle(ChangeRoleCommand command, CancellationToken cancellationToken)
    {
        await _users.LockAdminChangesAsync(cancellationToken);
        if (await _users.FindByIdForUpdateAsync(command.UserId, cancellationToken) is not { } user)
        {
            return UserErrors.NotFound;
        }

        var changed = user.ChangeRole(
            Enum.Parse<Role>(command.Role, ignoreCase: true),
            await _users.OtherAdminExistsAsync(user.Id, cancellationToken));
        if (changed.IsSuccess)
        {
            await _users.SaveChangesAsync(cancellationToken);
        }

        return changed;
    }
}
