using Microsoft.AspNetCore.Http;

namespace Anastasya.Modules.Identity.Infrastructure.Endpoints;

// HttpOnly keeps the token away from JavaScript. SameSite=Strict keeps other sites from sending it, which means the
// frontend must be on the same site as the API (app.example.com and api.example.com are, and so is any localhost port)
internal static class RefreshTokenCookie
{
    public const string Name = "refresh_token";

    public static string? Read(HttpContext context) => context.Request.Cookies[Name];

    public static void Write(HttpContext context, string token, DateTimeOffset expiresAt)
    {
        var options = Options();
        options.Expires = expiresAt;
        context.Response.Cookies.Append(Name, token, options);
    }

    public static void Delete(HttpContext context) => context.Response.Cookies.Delete(Name, Options());

    private static CookieOptions Options() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = AuthEndpoints.Prefix,
    };
}
