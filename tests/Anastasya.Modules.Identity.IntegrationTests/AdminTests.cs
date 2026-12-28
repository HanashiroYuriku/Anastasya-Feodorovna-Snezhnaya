using System.Net;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Modules.Identity.IntegrationTests.Support;

namespace Anastasya.Modules.Identity.IntegrationTests;

[Collection(AdminTestGroup.Name)]
public class AdminTests
{
    private readonly ApiFactory _api;
    private readonly TestClient _admin;
    private readonly TestClient _user;

    public AdminTests(ApiFactory api)
    {
        _api = api;
        _admin = api.CreateTestClient();
        _user = api.CreateTestClient();
    }

    [Fact]
    public async Task AdminEndpoints_NeedAnAdmin()
    {
        var user = await _user.RegisterAndLogin();
        var id = await _user.GetId(user.AccessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _user.ListUsers(null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _user.ListUsers(user.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _user.PutRole(user.AccessToken, id, "Admin")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _user.DeleteUser(user.AccessToken, id)).StatusCode);
    }

    [Fact]
    public async Task ListUsers_ReturnsOnePageNewestFirst()
    {
        var admin = await LoginAsOnlyAdmin();
        await _user.Register();

        // The search for the new user covers a few rows: other test classes register users at the same time
        var list = await TestClient.ReadJson(await _admin.ListUsers(admin.AccessToken, "?page=1&pageSize=50"));
        var first = await TestClient.ReadJson(await _admin.ListUsers(admin.AccessToken, "?page=-3&pageSize=1"));

        var emails = list.GetProperty("items").EnumerateArray().Select(u => u.GetProperty("email").GetString()).ToList();
        Assert.Contains(_user.Email, emails);
        Assert.True(emails.IndexOf(_user.Email) < emails.IndexOf(_admin.Email));
        Assert.Single(first.GetProperty("items").EnumerateArray());
        Assert.Equal(1, first.GetProperty("page").GetInt32());
        Assert.True(first.GetProperty("totalCount").GetInt32() >= 2);
    }

    [Fact]
    public async Task PutRole_PromotesAndDemotesWithImmediateEffect()
    {
        var admin = await LoginAsOnlyAdmin();
        var user = await _user.RegisterAndLogin();
        var id = await _user.GetId(user.AccessToken);

        Assert.Equal(HttpStatusCode.NoContent, (await _admin.PutRole(admin.AccessToken, id, "admin")).StatusCode);
        var promoted = await _user.Refresh(user.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, (await _user.ListUsers(promoted.AccessToken)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _admin.PutRole(admin.AccessToken, id, "User")).StatusCode);

        // This access token still says Admin
        Assert.Equal(HttpStatusCode.Forbidden, (await _user.PutRole(promoted.AccessToken, id, "Admin")).StatusCode);
    }

    [Theory]
    [InlineData("Tsaritsa")]
    [InlineData("2")]
    [InlineData(null)]
    public async Task PutRole_UnknownRole_Returns400(string? role)
    {
        var admin = await LoginAsOnlyAdmin();

        var response = await _admin.PutRole(admin.AccessToken, Guid.NewGuid(), role);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_EndsTheirAccess()
    {
        var admin = await LoginAsOnlyAdmin();
        var user = await _user.RegisterAndLogin();
        var id = await _user.GetId(user.AccessToken);

        Assert.Equal(HttpStatusCode.NoContent, (await _admin.DeleteUser(admin.AccessToken, id)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _user.Refresh(user.RefreshToken)).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await _admin.DeleteUser(admin.AccessToken, id)).StatusCode);
    }

    [Fact]
    public async Task LastAdmin_CannotBeDemotedOrDeleted()
    {
        var admin = await LoginAsOnlyAdmin();
        var id = await _admin.GetId(admin.AccessToken);

        var demoted = await _admin.PutRole(admin.AccessToken, id, "User");
        var deleted = await _admin.DeleteUser(admin.AccessToken, id);

        Assert.Equal(HttpStatusCode.Conflict, demoted.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, deleted.StatusCode);
        Assert.Equal(
            UserErrors.LastAdmin.Code,
            (await TestClient.ReadJson(deleted)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task TwoAdmins_SteppingDownAtTheSameTime_LeaveOne()
    {
        var first = await _admin.RegisterAndLogin();
        var second = await _user.RegisterAndLogin();
        var firstId = await _admin.GetId(first.AccessToken);
        var secondId = await _user.GetId(second.AccessToken);

        // A few rounds, because a race does not show up every time
        for (var round = 0; round < 5; round++)
        {
            await _api.SetAdmins(_admin.Email, _user.Email);

            var responses = await Task.WhenAll(
                _admin.PutRole(first.AccessToken, firstId, "User"),
                _user.PutRole(second.AccessToken, secondId, "User"));

            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        }
    }

    private async Task<Session> LoginAsOnlyAdmin()
    {
        var session = await _admin.RegisterAndLogin();
        await _api.SetAdmins(_admin.Email);
        return session;
    }
}
