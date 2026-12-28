using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Modules.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Anastasya.Modules.Identity.Infrastructure.Seeding;

// Creates the first admin at startup, because registering only ever creates normal users.
// Does nothing once any admin exists, so the settings can stay in place or be removed
internal sealed partial class AdminSeeder : IHostedService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IPasswordHasher _hasher;
    private readonly AdminSeedOptions _options;
    private readonly ILogger<AdminSeeder> _logger;

    public AdminSeeder(
        IServiceScopeFactory scopes,
        IPasswordHasher hasher,
        IOptions<AdminSeedOptions> options,
        ILogger<AdminSeeder> logger)
    {
        _scopes = scopes;
        _hasher = hasher;
        _options = options.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // Checked before touching the database, so the API also starts before the first migration
        if (string.IsNullOrWhiteSpace(_options.Email) || string.IsNullOrWhiteSpace(_options.Password))
        {
            NotConfigured(AdminSeedOptions.SectionName);
            return;
        }

        await using var scope = _scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        if (await context.Users.AnyAsync(u => u.Role == Role.Admin, cancellationToken))
        {
            return;
        }

        var admin = CreateAdmin();
        var added = await scope.ServiceProvider.GetRequiredService<IUserRepository>().AddAsync(admin, cancellationToken);
        if (added.IsSuccess)
        {
            Created(admin.Id);
        }
        else
        {
            // Never promote the existing account: whoever registered this address first would become admin
            EmailTaken();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private User CreateAdmin()
    {
        var email = Email.Create(_options.Email);
        var user = email.IsSuccess
            ? User.Register(email.Value, _options.FullName, _options.Password, _hasher)
            : email.Error;
        if (user.IsFailure)
        {
            throw new InvalidOperationException($"{AdminSeedOptions.SectionName} is not valid: {user.Error.Message}");
        }

        user.Value.ChangeRole(Role.Admin, otherAdminExists: false);
        return user.Value;
    }

    [LoggerMessage(LogLevel.Information, "{Section} has no email and password, so no admin is created")]
    private partial void NotConfigured(string section);

    [LoggerMessage(LogLevel.Information, "First admin created with id {UserId}")]
    private partial void Created(Guid userId);

    [LoggerMessage(LogLevel.Warning, "No admin was created: the configured email already belongs to a normal user")]
    private partial void EmailTaken();
}
