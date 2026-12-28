using Anastasya.Modules.Identity.Domain.Users;

namespace Anastasya.Modules.Identity.Application.Abstractions;

public interface ITokenService
{
    string CreateAccessToken(User user, DateTimeOffset now);

    NewRefreshToken CreateRefreshToken(DateTimeOffset now);

    string HashRefreshToken(string token);
}

// Token goes to the client, Hash goes to the database
public sealed record NewRefreshToken(string Token, string Hash, DateTimeOffset ExpiresAt);
