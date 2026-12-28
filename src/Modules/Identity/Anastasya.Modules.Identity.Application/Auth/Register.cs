using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Commands;
using FluentValidation;

namespace Anastasya.Modules.Identity.Application.Auth;

public sealed record RegisterCommand(string Email, string FullName, string Password) : ICommand<Result<Guid>>;

internal sealed class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator()
    {
        RuleFor(c => c.Email)
            .Must(email => Email.Create(email).IsSuccess)
            .WithMessage(UserErrors.InvalidEmail.Message);

        RuleFor(c => c.FullName).NotEmpty().MaximumLength(User.MaxFullNameLength);

        RuleFor(c => c.Password).NotEmpty().Length(User.MinPasswordLength, User.MaxPasswordLength);
    }
}

public sealed class RegisterHandler : ICommandHandler<RegisterCommand, Result<Guid>>
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;

    public RegisterHandler(IUserRepository users, IPasswordHasher hasher)
    {
        _users = users;
        _hasher = hasher;
    }

    public async Task<Result<Guid>> Handle(RegisterCommand command, CancellationToken cancellationToken)
    {
        var email = Email.Create(command.Email);
        if (email.IsFailure)
        {
            return email.Error;
        }

        var user = User.Register(email.Value, command.FullName, command.Password, _hasher);
        if (user.IsFailure)
        {
            return user.Error;
        }

        var added = await _users.AddAsync(user.Value, cancellationToken);

        return added.IsSuccess ? user.Value.Id : added.Error;
    }
}
