using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Modules.Identity.Infrastructure.Persistence;
using Anastasya.Shared.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Anastasya.Modules.Identity.Infrastructure.Authentication;

// Reads the role from the database, not from the access token. A token keeps its old role until it expires, and in
// that time an admin who was just removed could make themselves admin again
internal sealed class ActiveAdminRequirement : IAuthorizationRequirement
{
    public const string Policy = "ActiveAdmin";
}

internal sealed class ActiveAdminHandler : AuthorizationHandler<ActiveAdminRequirement>
{
    private readonly IdentityDbContext _context;
    private readonly ICurrentUser _currentUser;

    public ActiveAdminHandler(IdentityDbContext context, ICurrentUser currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ActiveAdminRequirement requirement)
    {
        if (_currentUser.Id is { } id && await _context.Users.AnyAsync(u => u.Id == id && u.Role == Role.Admin))
        {
            context.Succeed(requirement);
        }
    }
}
