using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Modules.Identity.Infrastructure.Persistence;
using Anastasya.Modules.Identity.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(ApiFactory))]

namespace Anastasya.Modules.Identity.IntegrationTests.Support;

// One API and one database shared by every test: register your own user (see TestClient) instead of
// relying on an empty database
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        await WithDbContext(context => context.Database.MigrateAsync());
    }

    public async Task WithDbContext(Func<IdentityDbContext, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<IdentityDbContext>());
    }

    // Makes exactly these users admin and everyone else a normal user
    public Task SetAdmins(params string[] emails) => WithDbContext(async context =>
    {
        var admins = emails.Select(e => Email.Create(e).Value).ToList();
        await context.Users
            .Where(u => u.Role == Role.Admin && !admins.Contains(u.Email))
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Role, Role.User));
        await context.Users
            .Where(u => admins.Contains(u.Email))
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Role, Role.Admin));
    });

    // The refresh token cookie is Secure, so the address has to be https.
    // Cookies are handled by TestClient, because some tests replay an old one
    public TestClient CreateTestClient() => CreateTestClient(this);

    // For a host with other settings, made with WithWebHostBuilder
    public static TestClient CreateTestClient(WebApplicationFactory<Program> api, string? email = null) => new(api.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = false,
    }), email);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Database", _postgres.GetConnectionString());
        builder.UseSetting("Identity:Jwt:SigningKey", "integration-tests-signing-key-32-bytes-or-more");

        // All tests share one client address
        builder.UseSetting("Identity:RateLimit:PermitLimit", "100000");
    }
}
