using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Shared.Application.Paging;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Queries;

namespace Anastasya.Modules.Identity.Application.Admin;

public sealed record ListUsersQuery(PageRequest Page) : IQuery<Result<PagedList<UserSummary>>>;

public sealed record UserSummary(Guid Id, string Email, string FullName, string Role, DateTimeOffset CreatedAt);

public sealed class ListUsersHandler : IQueryHandler<ListUsersQuery, Result<PagedList<UserSummary>>>
{
    private readonly IUserRepository _users;

    public ListUsersHandler(IUserRepository users)
    {
        _users = users;
    }

    public async Task<Result<PagedList<UserSummary>>> Handle(
        ListUsersQuery query,
        CancellationToken cancellationToken)
    {
        var users = await _users.ListAsync(query.Page, cancellationToken);
        var items = users.Items
            .Select(u => new UserSummary(u.Id, u.Email.Value, u.FullName, u.Role.ToString(), u.CreatedAt))
            .ToList();

        return new PagedList<UserSummary>(items, users.Page, users.PageSize, users.TotalCount);
    }
}
