using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Shared.Application.Abstractions;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Commands;
using FluentValidation;

namespace Anastasya.Modules.Identity.Application.Users;

public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword) : ICommand<Result>;

internal sealed class ChangePasswordValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordValidator()
    {
        RuleFor(c => c.CurrentPassword).NotEmpty().MaximumLength(User.MaxPasswordLength);
        RuleFor(c => c.NewPassword).NotEmpty().Length(User.MinPasswordLength, User.MaxPasswordLength);
    }
}

public sealed class ChangePasswordHandler : ICommandHandler<ChangePasswordCommand, Result>
{
    private readonly IUserRepository _users;
    private readonly ICurrentUser _currentUser;
    private readonly IPasswordHasher _hasher;
    private readonly TimeProvider _timeProvider;

    public ChangePasswordHandler(
        IUserRepository users,
        ICurrentUser currentUser,
        IPasswordHasher hasher,
        TimeProvider timeProvider)
    {
        _users = users;
        _currentUser = currentUser;
        _hasher = hasher;
        _timeProvider = timeProvider;
    }

    public async Task<Result> Handle(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        if (_currentUser.Id is not { } id
            || await _users.FindByIdForUpdateAsync(id, cancellationToken) is not { } user)
        {
            return UserErrors.NotFound;
        }

        var changed = user.ChangePassword(
            command.CurrentPassword,
            command.NewPassword,
            _hasher,
            _timeProvider.GetUtcNow());
        if (changed.IsSuccess)
        {
            await _users.SaveChangesAsync(cancellationToken);
        }

        return changed;
    }
}
