using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Anastasya.Modules.Identity.IntegrationTests.Support;

public sealed record Session(HttpStatusCode Status, string? AccessToken, string? RefreshToken);

public sealed class TestClient
{
    public const string Password = "correct-password";

    private readonly HttpClient _http;

    public TestClient(HttpClient http, string? email = null)
    {
        _http = http;
        Email = email ?? $"{Guid.NewGuid():N}@example.com";
    }

    public string Email { get; }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static async Task<JsonElement> ReadJson(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Ct);

    public Task<HttpResponseMessage> Register(string? email = null) =>
        _http.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { email = email ?? Email, fullName = "Anastasya", password = Password },
            Ct);

    public async Task<Session> RegisterAndLogin()
    {
        Assert.Equal(HttpStatusCode.Created, (await Register()).StatusCode);

        var session = await Login();
        Assert.Equal(HttpStatusCode.OK, session.Status);
        return session;
    }

    public Task<HttpResponseMessage> LoginRaw(string password = Password) =>
        _http.PostAsJsonAsync("/api/v1/auth/login", new { email = Email, password }, Ct);

    public async Task<Session> Login(string password = Password) => await ToSession(await LoginRaw(password));

    public Task<HttpResponseMessage> RefreshRaw(string? refreshToken) =>
        Send(HttpMethod.Post, "/api/v1/auth/refresh", refreshToken: refreshToken);

    public async Task<Session> Refresh(string? refreshToken) => await ToSession(await RefreshRaw(refreshToken));

    public Task<HttpResponseMessage> Logout(string? refreshToken) =>
        Send(HttpMethod.Post, "/api/v1/auth/logout", refreshToken: refreshToken);

    public Task<HttpResponseMessage> GetMe(string? accessToken) =>
        Send(HttpMethod.Get, "/api/v1/users/me", accessToken);

    public Task<HttpResponseMessage> PutMe(string? accessToken, object body) =>
        Send(HttpMethod.Put, "/api/v1/users/me", accessToken, body: body);

    public Task<HttpResponseMessage> PutPassword(string? accessToken, object body) =>
        Send(HttpMethod.Put, "/api/v1/users/me/password", accessToken, body: body);

    public async Task<Guid> GetId(string? accessToken) =>
        (await ReadJson(await GetMe(accessToken))).GetProperty("id").GetGuid();

    public Task<HttpResponseMessage> ListUsers(string? accessToken, string query = "") =>
        Send(HttpMethod.Get, "/api/v1/users" + query, accessToken);

    public Task<HttpResponseMessage> PutRole(string? accessToken, Guid userId, string? role) =>
        Send(HttpMethod.Put, $"/api/v1/users/{userId}/role", accessToken, body: new { role });

    public Task<HttpResponseMessage> DeleteUser(string? accessToken, Guid userId) =>
        Send(HttpMethod.Delete, $"/api/v1/users/{userId}", accessToken);

    private Task<HttpResponseMessage> Send(
        HttpMethod method,
        string path,
        string? accessToken = null,
        string? refreshToken = null,
        object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        if (refreshToken is not null)
        {
            request.Headers.Add("Cookie", $"refresh_token={refreshToken}");
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return _http.SendAsync(request, Ct);
    }

    private static async Task<Session> ToSession(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            return new Session(response.StatusCode, null, null);
        }

        var accessToken = (await ReadJson(response)).GetProperty("accessToken").GetString();
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));

        return new Session(response.StatusCode, accessToken, cookie.Split(';')[0].Split('=', 2)[1]);
    }
}
