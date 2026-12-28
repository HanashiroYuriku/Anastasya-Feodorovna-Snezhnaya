using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Shared.Application.Abstractions;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Queries;

namespace Anastasya.Modules.Identity.Application.Users;

public sealed record GetProfileQuery : IQuery<Result<Profile>>;

public sealed record Profile(Guid Id, string Email, string FullName, string Role);

public sealed class GetProfileHandler : IQueryHandler<GetProfileQuery, Result<Profile>>
{
    private readonly IUserRepository _users;
    private readonly ICurrentUser _currentUser;

    public GetProfileHandler(IUserRepository users, ICurrentUser currentUser)
    {
        _users = users;
        _currentUser = currentUser;
    }

    public async Task<Result<Profile>> Handle(GetProfileQuery query, CancellationToken cancellationToken)
    {
        if (_currentUser.Id is not { } id || await _users.FindByIdAsync(id, cancellationToken) is not { } user)
        {
            return UserErrors.NotFound;
        }

        return new Profile(user.Id, user.Email.Value, user.FullName, user.Role.ToString());
    }
}
