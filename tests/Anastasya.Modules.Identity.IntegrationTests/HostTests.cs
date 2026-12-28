using System.Net;
using Anastasya.Modules.Identity.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Anastasya.Modules.Identity.IntegrationTests;

public class HostTests
{
    private readonly ApiFactory _api;

    public HostTests(ApiFactory api)
    {
        _api = api;
    }

    [Fact]
    public async Task Health_WithDatabase_IsHealthy()
    {
        using var client = _api.CreateClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public Task Migrations_MatchTheModel() => _api.WithDbContext(context =>
    {
        Assert.False(context.Database.HasPendingModelChanges(), "Run dotnet ef migrations add.");
        return Task.CompletedTask;
    });

    [Theory]
    [InlineData("")]
    [InlineData("too-short")]
    public void Startup_WithoutAStrongSigningKey_Fails(string key)
    {
        using var api = _api.WithWebHostBuilder(b => b.UseSetting("Identity:Jwt:SigningKey", key));

        Assert.Throws<OptionsValidationException>(() => api.CreateClient());
    }
}
