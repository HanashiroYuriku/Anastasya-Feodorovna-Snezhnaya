using Anastasya.Modules.Identity.Application.Auth;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Modules.Identity.Infrastructure.RateLimiting;
using Anastasya.Shared.Domain.Results;
using Anastasya.Shared.Infrastructure.Http;
using Cortex.Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Anastasya.Modules.Identity.Infrastructure.Endpoints;

public sealed record AccessTokenResponse(string AccessToken);

public sealed record RegisterResponse(Guid Id);

internal static class AuthEndpoints
{
    public const string Prefix = "/api/v1/auth";

    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(Prefix).WithTags("Auth");

        group.MapPost("/register", Register)
            .WithSummary("Create an account")
            .RequireRateLimiting(AuthRateLimit.Policy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .Produces<RegisterResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/login", Login)
            .WithSummary("Log in")
            .RequireRateLimiting(AuthRateLimit.Policy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithDescription("Returns the access token and sets the refresh token as an HttpOnly cookie.")
            .Produces<AccessTokenResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/refresh", Refresh)
            .WithSummary("Get a new access token")
            .WithDescription("Uses and replaces the refresh token cookie. Reusing an old one ends every session.")
            .Produces<AccessTokenResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", Logout)
            .WithSummary("End this session")
            .Produces(StatusCodes.Status204NoContent);
    }

    private static async Task<IResult> Register(
        RegisterCommand command,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(command, cancellationToken);

        return result.IsSuccess
            ? Results.Created(UserEndpoints.MePath, new RegisterResponse(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<IResult> Login(
        LoginCommand command,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken) =>
        ToResponse(await mediator.SendAsync(command, cancellationToken), context);

    private static async Task<IResult> Refresh(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (RefreshTokenCookie.Read(context) is not { Length: > 0 } token)
        {
            return UserErrors.InvalidRefreshToken.ToProblem();
        }

        return ToResponse(await mediator.SendAsync(new RefreshSessionCommand(token), cancellationToken), context);
    }

    private static async Task<IResult> Logout(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (RefreshTokenCookie.Read(context) is { Length: > 0 } token)
        {
            await mediator.SendAsync(new LogoutCommand(token), cancellationToken);
        }

        RefreshTokenCookie.Delete(context);
        return Results.NoContent();
    }

    // The refresh token only travels in the cookie, never in a response body
    private static IResult ToResponse(Result<SessionTokens> result, HttpContext context)
    {
        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        RefreshTokenCookie.Write(context, result.Value.RefreshToken, result.Value.RefreshTokenExpiresAt);
        return Results.Ok(new AccessTokenResponse(result.Value.AccessToken));
    }
}
