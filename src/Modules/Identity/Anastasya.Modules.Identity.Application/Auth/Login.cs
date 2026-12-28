using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Commands;
using FluentValidation;

namespace Anastasya.Modules.Identity.Application.Auth;

public sealed record LoginCommand(string Email, string Password) : ICommand<Result<SessionTokens>>;

internal sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(c => c.Email).NotEmpty();
        RuleFor(c => c.Password).NotEmpty().MaximumLength(User.MaxPasswordLength);
    }
}

public sealed class LoginHandler : ICommandHandler<LoginCommand, Result<SessionTokens>>
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly TimeProvider _timeProvider;

    public LoginHandler(
        IUserRepository users,
        IPasswordHasher hasher,
        ITokenService tokens,
        TimeProvider timeProvider)
    {
        _users = users;
        _hasher = hasher;
        _tokens = tokens;
        _timeProvider = timeProvider;
    }

    public async Task<Result<SessionTokens>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var email = Email.Create(command.Email);
        var user = email.IsSuccess
            ? await _users.FindByEmailForUpdateAsync(email.Value, cancellationToken)
            : null;

        if (user is null)
        {
            // Same work as a real check, so the response time does not tell whether the address is registered
            _hasher.Hash(command.Password);
            return UserErrors.InvalidCredentials;
        }

        var now = _timeProvider.GetUtcNow();
        var login = user.Login(command.Password, _hasher, now);
        if (login.IsFailure)
        {
            // The failed attempt itself has to be stored
            await _users.SaveChangesAsync(cancellationToken);
            return login.Error;
        }

        var refreshToken = _tokens.CreateRefreshToken(now);
        user.StartSession(refreshToken.Hash, now, refreshToken.ExpiresAt);
        await _users.SaveChangesAsync(cancellationToken);

        return new SessionTokens(_tokens.CreateAccessToken(user, now), refreshToken.Token, refreshToken.ExpiresAt);
    }
}
