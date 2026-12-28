using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Anastasya.Modules.Identity.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Anastasya.Modules.Identity.IntegrationTests;

public class HostTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ApiFactory _api;

    public HostTests(ApiFactory api)
    {
        _api = api;
    }

    [Fact]
    public async Task Health_WithDatabase_IsHealthy()
    {
        using var client = _api.CreateClient();

        var response = await client.GetAsync("/health", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public Task Migrations_MatchTheModel() => _api.WithDbContext(context =>
    {
        Assert.False(context.Database.HasPendingModelChanges(), "Run dotnet ef migrations add.");
        return Task.CompletedTask;
    });

    [Fact]
    public async Task ApiDocs_MarkOnlyProtectedEndpointsAsNeedingAToken()
    {
        using var client = _api.CreateClient();

        var paths = (await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json", Ct)).GetProperty("paths");

        var me = paths.GetProperty("/api/v1/users/me").GetProperty("get");
        Assert.True(me.GetProperty("security")[0].TryGetProperty("Bearer", out _));
        Assert.False(paths.GetProperty("/api/v1/auth/login").GetProperty("post").TryGetProperty("security", out _));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/scalar/v1", Ct)).StatusCode);
    }

    [Fact]
    public async Task ApiDocs_InProduction_AreNotServed()
    {
        await using var api = _api.WithWebHostBuilder(b => b.UseEnvironment("Production"));
        using var client = api.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/openapi/v1.json", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/scalar/v1", Ct)).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("too-short")]
    public void Startup_WithoutAStrongSigningKey_Fails(string key)
    {
        using var api = _api.WithWebHostBuilder(b => b.UseSetting("Identity:Jwt:SigningKey", key));

        Assert.Throws<OptionsValidationException>(() => api.CreateClient());
    }
}
