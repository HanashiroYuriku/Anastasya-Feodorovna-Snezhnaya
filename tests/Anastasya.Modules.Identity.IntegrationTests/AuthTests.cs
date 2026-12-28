using System.Net;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Modules.Identity.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace Anastasya.Modules.Identity.IntegrationTests;

public class AuthTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ApiFactory _api;
    private readonly TestClient _client;

    public AuthTests(ApiFactory api)
    {
        _api = api;
        _client = api.CreateTestClient();
    }

    [Fact]
    public async Task Register_SameEmailInOtherCasing_Returns409()
    {
        await _client.Register();

        var response = await _client.Register(_client.Email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("user.email_taken", await Code(response));
    }

    [Fact]
    public async Task Register_SameEmailInParallel_CreatesOneUser()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => _client.Register()));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Register_InvalidInput_ReportsTheField()
    {
        var response = await _client.Register("not-an-email");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await TestClient.ReadJson(response);
        Assert.Equal("validation.failed", problem.GetProperty("code").GetString());
        Assert.Equal(
            UserErrors.InvalidEmail.Message,
            problem.GetProperty("errors").GetProperty("email")[0].GetString());
    }

    [Fact]
    public async Task Login_SendsRefreshTokenOnlyInAProtectedCookie()
    {
        await _client.Register();

        var response = await _client.LoginRaw();

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Single((await TestClient.ReadJson(response)).EnumerateObject());
    }

    [Fact]
    public async Task Database_HoldsNoUsableSecrets()
    {
        var session = await _client.RegisterAndLogin();

        await _api.WithDbContext(async context =>
        {
            var email = Email.Create(_client.Email).Value;
            var user = await context.Users.Include(u => u.RefreshTokens).SingleAsync(u => u.Email == email, Ct);

            Assert.DoesNotContain(TestClient.Password, user.PasswordHash, StringComparison.Ordinal);
            Assert.NotEqual(session.RefreshToken, Assert.Single(user.RefreshTokens).TokenHash);
        });
    }

    [Fact]
    public async Task Login_UnknownEmailAndWrongPassword_LookTheSame()
    {
        var unknown = await _client.LoginRaw();
        await _client.Register();
        var wrong = await _client.LoginRaw("wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(await Code(unknown), await Code(wrong));
    }

    [Fact]
    public async Task Login_ParallelWrongPasswords_CannotSlipPastTheLimit()
    {
        await _client.Register();

        var responses = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => _client.LoginRaw("wrong-password")));
        var codes = await Task.WhenAll(responses.Select(Code));

        Assert.Equal(User.MaxFailedLogins, codes.Count(c => c == UserErrors.InvalidCredentials.Code));
        Assert.Equal(12 - User.MaxFailedLogins, codes.Count(c => c == UserErrors.LockedOut.Code));
        Assert.Equal(UserErrors.LockedOut.Code, await Code(await _client.LoginRaw()));
    }

    [Fact]
    public async Task Refresh_ReplacesTheTokenAndKeepsOtherDevices()
    {
        var phone = await _client.RegisterAndLogin();
        var laptop = await _client.Login();

        var refreshed = await _client.Refresh(phone.RefreshToken);

        Assert.Equal(HttpStatusCode.OK, refreshed.Status);
        Assert.NotEqual(phone.RefreshToken, refreshed.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetMe(refreshed.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.Refresh(laptop.RefreshToken)).Status);
    }

    [Fact]
    public async Task Refresh_ReusedToken_EndsEverySession()
    {
        var phone = await _client.RegisterAndLogin();
        var laptop = await _client.Login();
        var refreshed = await _client.Refresh(phone.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Refresh(phone.RefreshToken)).Status);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Refresh(refreshed.RefreshToken)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Refresh(laptop.RefreshToken)).Status);
    }

    [Fact]
    public async Task Refresh_SameTokenInParallel_WorksOnce()
    {
        var session = await _client.RegisterAndLogin();

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => _client.Refresh(session.RefreshToken)));

        Assert.Single(results, r => r.Status == HttpStatusCode.OK);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("made-up")]
    public async Task Refresh_WithoutAValidToken_Returns401(string? token)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Refresh(token)).Status);
    }

    [Fact]
    public async Task Logout_EndsThatSession()
    {
        var phone = await _client.RegisterAndLogin();
        var laptop = await _client.Login();

        Assert.Equal(HttpStatusCode.NoContent, (await _client.Logout(phone.RefreshToken)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Refresh(phone.RefreshToken)).Status);
        Assert.Equal(HttpStatusCode.OK, (await _client.Refresh(laptop.RefreshToken)).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.Logout(null)).StatusCode);
    }

    [Fact]
    public async Task DeletedUser_CannotLogInAndFreesTheEmail()
    {
        var session = await _client.RegisterAndLogin();
        await _api.WithDbContext(async context =>
        {
            var email = Email.Create(_client.Email).Value;
            context.Users.Remove(await context.Users.SingleAsync(u => u.Email == email, Ct));
            await context.SaveChangesAsync(Ct);
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Login()).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Refresh(session.RefreshToken)).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetMe(session.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await _client.Register()).StatusCode);
    }

    private static async Task<string?> Code(HttpResponseMessage response) =>
        (await TestClient.ReadJson(response)).GetProperty("code").GetString();
}
