using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Shared.Application.Abstractions;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Commands;
using FluentValidation;

namespace Anastasya.Modules.Identity.Application.Users;

public sealed record UpdateProfileCommand(string FullName) : ICommand<Result>;

internal sealed class UpdateProfileValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileValidator()
    {
        RuleFor(c => c.FullName).NotEmpty().MaximumLength(User.MaxFullNameLength);
    }
}

public sealed class UpdateProfileHandler : ICommandHandler<UpdateProfileCommand, Result>
{
    private readonly IUserRepository _users;
    private readonly ICurrentUser _currentUser;

    public UpdateProfileHandler(IUserRepository users, ICurrentUser currentUser)
    {
        _users = users;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(UpdateProfileCommand command, CancellationToken cancellationToken)
    {
        if (_currentUser.Id is not { } id
            || await _users.FindByIdForUpdateAsync(id, cancellationToken) is not { } user)
        {
            return UserErrors.NotFound;
        }

        var updated = user.UpdateProfile(command.FullName);
        if (updated.IsSuccess)
        {
            await _users.SaveChangesAsync(cancellationToken);
        }

        return updated;
    }
}
