using System.Net;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Modules.Identity.IntegrationTests.Support;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace Anastasya.Modules.Identity.IntegrationTests;

// The only tests that create admins. They share a class so they run one after another
public class AdminSeederTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ApiFactory _api;

    public AdminSeederTests(ApiFactory api)
    {
        _api = api;
    }

    [Fact]
    public async Task Startup_WithoutAnyAdmin_CreatesOneAndOnlyOne()
    {
        await RemoveAdmins();

        await using var first = StartWith("first-admin@example.com");
        var client = ApiFactory.CreateTestClient(first, "first-admin@example.com");
        var session = await client.Login();
        var profile = await TestClient.ReadJson(await client.GetMe(session.AccessToken));
        Assert.Equal("Admin", profile.GetProperty("role").GetString());

        await using var second = StartWith("second-admin@example.com");
        var other = ApiFactory.CreateTestClient(second, "second-admin@example.com");
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.Login()).Status);
    }

    [Fact]
    public async Task Startup_EmailOfANormalUser_DoesNotPromoteThem()
    {
        await RemoveAdmins();
        var client = _api.CreateTestClient();
        await client.RegisterAndLogin();

        await using var api = StartWith(client.Email);
        api.CreateClient().Dispose();

        await _api.WithDbContext(async context =>
            Assert.False(await context.Users.AnyAsync(u => u.Role == Role.Admin, Ct)));
    }

    [Fact]
    public async Task Startup_WithAWeakAdminPassword_Fails()
    {
        await RemoveAdmins();
        await using var api = StartWith("weak@example.com", "short");

        Assert.Throws<InvalidOperationException>(() => api.CreateClient());
    }

    private WebApplicationFactory<Program> StartWith(string email, string password = TestClient.Password) =>
        _api.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Identity:AdminSeed:Email", email);
            builder.UseSetting("Identity:AdminSeed:Password", password);
        });

    private Task RemoveAdmins() => _api.WithDbContext(async context =>
    {
        context.Users.RemoveRange(await context.Users.Where(u => u.Role == Role.Admin).ToListAsync(Ct));
        await context.SaveChangesAsync(Ct);
    });
}
