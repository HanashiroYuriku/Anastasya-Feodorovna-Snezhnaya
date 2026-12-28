namespace Anastasya.Modules.Identity.Application.Auth;

public sealed record SessionTokens(string AccessToken, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt);
