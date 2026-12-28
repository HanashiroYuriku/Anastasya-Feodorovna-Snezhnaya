using System.Net;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Modules.Identity.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace Anastasya.Modules.Identity.IntegrationTests;

public class UserTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ApiFactory _api;
    private readonly TestClient _client;

    public UserTests(ApiFactory api)
    {
        _api = api;
        _client = api.CreateTestClient();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-token")]
    public async Task GetMe_WithoutAValidToken_Returns401Problem(string? token)
    {
        var response = await _client.GetMe(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetMe_ReturnsTheLoggedInUser()
    {
        var session = await _client.RegisterAndLogin();

        var profile = await TestClient.ReadJson(await _client.GetMe(session.AccessToken));

        Assert.Equal(_client.Email, profile.GetProperty("email").GetString());
        Assert.Equal("Anastasya", profile.GetProperty("fullName").GetString());
        Assert.Equal("User", profile.GetProperty("role").GetString());
    }

    [Fact]
    public async Task PutMe_ChangesTheNameAndRecordsWhoDidIt()
    {
        var session = await _client.RegisterAndLogin();

        var response = await _client.PutMe(session.AccessToken, new { fullName = "Tsaritsa" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await _api.WithDbContext(async context =>
        {
            var email = Email.Create(_client.Email).Value;
            var user = await context.Users.SingleAsync(u => u.Email == email, Ct);
            Assert.Equal("Tsaritsa", user.FullName);
            Assert.Equal(user.Id, user.UpdatedBy);
            Assert.NotNull(user.UpdatedAt);
        });
    }

    [Fact]
    public async Task PutMe_MissingName_Returns400()
    {
        var session = await _client.RegisterAndLogin();

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutMe(session.AccessToken, new { })).StatusCode);
    }

    [Fact]
    public async Task PutPassword_ReplacesThePasswordAndEndsSessions()
    {
        var session = await _client.RegisterAndLogin();

        var response = await _client.PutPassword(
            session.AccessToken,
            new { currentPassword = TestClient.Password, newPassword = "another-password" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Refresh(session.RefreshToken)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Login()).Status);
        Assert.Equal(HttpStatusCode.OK, (await _client.Login("another-password")).Status);
    }

    [Fact]
    public async Task PutPassword_WrongCurrentPassword_Returns400()
    {
        var session = await _client.RegisterAndLogin();

        var response = await _client.PutPassword(
            session.AccessToken,
            new { currentPassword = "wrong-password", newPassword = "another-password" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
