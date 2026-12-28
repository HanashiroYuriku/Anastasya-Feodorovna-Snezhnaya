using Anastasya.Modules.Identity.Application.Users;
using Anastasya.Modules.Identity.Infrastructure.RateLimiting;
using Anastasya.Shared.Infrastructure.Http;
using Cortex.Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Anastasya.Modules.Identity.Infrastructure.Endpoints;

internal static class UserEndpoints
{
    public const string MePath = "/api/v1/users/me";

    public static void MapUserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(MePath)
            .WithTags("Users")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/", GetProfile)
            .WithSummary("Get your profile")
            .Produces<Profile>();

        group.MapPut("/", UpdateProfile)
            .WithSummary("Update your profile")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPut("/password", ChangePassword)
            .WithSummary("Change your password")
            .RequireRateLimiting(AuthRateLimit.Policy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithDescription("Ends every session, this one included.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static async Task<IResult> GetProfile(IMediator mediator, CancellationToken cancellationToken)
    {
        var result = await mediator.QueryAsync(new GetProfileQuery(), cancellationToken);

        return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<IResult> UpdateProfile(
        UpdateProfileCommand command,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(command, cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
    }

    // Ends every session, this one included: the client has to log in again once its access token expires
    private static async Task<IResult> ChangePassword(
        ChangePasswordCommand command,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(command, cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
    }
}
