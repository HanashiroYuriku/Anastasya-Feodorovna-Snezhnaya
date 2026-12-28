using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Commands;

namespace Anastasya.Modules.Identity.Application.Auth;

public sealed record LogoutCommand(string RefreshToken) : ICommand<Result>;

public sealed class LogoutHandler : ICommandHandler<LogoutCommand, Result>
{
    private readonly IUserRepository _users;
    private readonly ITokenService _tokens;
    private readonly TimeProvider _timeProvider;

    public LogoutHandler(IUserRepository users, ITokenService tokens, TimeProvider timeProvider)
    {
        _users = users;
        _tokens = tokens;
        _timeProvider = timeProvider;
    }

    public async Task<Result> Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        var tokenHash = _tokens.HashRefreshToken(command.RefreshToken);
        var user = await _users.FindByRefreshTokenForUpdateAsync(tokenHash, cancellationToken);
        if (user is not null)
        {
            user.EndSession(tokenHash, _timeProvider.GetUtcNow());
            await _users.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
