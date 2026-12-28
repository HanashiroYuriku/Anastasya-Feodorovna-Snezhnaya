using Anastasya.Modules.Identity.Application.Admin;
using Anastasya.Modules.Identity.Infrastructure.Authentication;
using Anastasya.Shared.Application.Paging;
using Anastasya.Shared.Infrastructure.Http;
using Cortex.Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Anastasya.Modules.Identity.Infrastructure.Endpoints;

public sealed record ChangeRoleRequest(string Role);

internal static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/users")
            .WithTags("Admin")
            .RequireAuthorization(ActiveAdminRequirement.Policy)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", ListUsers)
            .WithSummary("List users, newest first")
            .WithDescription($"pageSize is {PageRequest.DefaultSize} by default and at most {PageRequest.MaxSize}.")
            .Produces<PagedList<UserSummary>>();

        group.MapPut("/{id:guid}/role", ChangeRole)
            .WithSummary("Change a user's role")
            .WithDescription("Fails with 409 if it would leave the system without an admin.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:guid}", DeleteUser)
            .WithSummary("Delete a user")
            .WithDescription("Fails with 409 if it would leave the system without an admin.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> ListUsers(
        int? page,
        int? pageSize,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var query = new ListUsersQuery(new PageRequest(page, pageSize));
        var result = await mediator.QueryAsync(query, cancellationToken);

        return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<IResult> ChangeRole(
        Guid id,
        ChangeRoleRequest request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(new ChangeRoleCommand(id, request.Role), cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
    }

    private static async Task<IResult> DeleteUser(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(new DeleteUserCommand(id), cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
    }
}
