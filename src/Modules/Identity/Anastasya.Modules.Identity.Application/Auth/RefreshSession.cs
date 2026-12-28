using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Commands;

namespace Anastasya.Modules.Identity.Application.Auth;

public sealed record RefreshSessionCommand(string RefreshToken) : ICommand<Result<SessionTokens>>;

public sealed class RefreshSessionHandler : ICommandHandler<RefreshSessionCommand, Result<SessionTokens>>
{
    private readonly IUserRepository _users;
    private readonly ITokenService _tokens;
    private readonly TimeProvider _timeProvider;

    public RefreshSessionHandler(IUserRepository users, ITokenService tokens, TimeProvider timeProvider)
    {
        _users = users;
        _tokens = tokens;
        _timeProvider = timeProvider;
    }

    public async Task<Result<SessionTokens>> Handle(
        RefreshSessionCommand command,
        CancellationToken cancellationToken)
    {
        var tokenHash = _tokens.HashRefreshToken(command.RefreshToken);
        var user = await _users.FindByRefreshTokenForUpdateAsync(tokenHash, cancellationToken);
        if (user is null)
        {
            return UserErrors.InvalidRefreshToken;
        }

        var now = _timeProvider.GetUtcNow();
        var newToken = _tokens.CreateRefreshToken(now);
        var refreshed = user.RefreshSession(tokenHash, newToken.Hash, now, newToken.ExpiresAt);

        // Also on failure: a reused token has just revoked every session
        await _users.SaveChangesAsync(cancellationToken);

        return refreshed.IsSuccess
            ? new SessionTokens(_tokens.CreateAccessToken(user, now), newToken.Token, newToken.ExpiresAt)
            : refreshed.Error;
    }
}
