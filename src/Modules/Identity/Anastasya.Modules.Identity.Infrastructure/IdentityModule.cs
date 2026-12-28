using Anastasya.Modules.Identity.Application.Abstractions;
using Anastasya.Modules.Identity.Infrastructure.Authentication;
using Anastasya.Modules.Identity.Infrastructure.Endpoints;
using Anastasya.Modules.Identity.Infrastructure.Persistence;
using Anastasya.Modules.Identity.Infrastructure.RateLimiting;
using Anastasya.Modules.Identity.Infrastructure.Seeding;
using Anastasya.Shared.Application;
using Anastasya.Shared.Infrastructure.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Anastasya.Modules.Identity.Infrastructure;

// The module's only entry point for the host: services and endpoints are registered here, not in Program.cs
public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        services.AddModuleApplication<IUserRepository>();
        services.AddModuleDbContext<IdentityDbContext>(IdentityDbContext.SchemaName);
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddJwtAuthentication();
        services.AddAuthRateLimit();

        services.AddOptions<AdminSeedOptions>().BindConfiguration(AdminSeedOptions.SectionName);
        services.AddHostedService<AdminSeeder>();

        return services;
    }

    public static IEndpointRouteBuilder MapIdentityModule(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapAuthEndpoints();
        endpoints.MapUserEndpoints();
        endpoints.MapAdminEndpoints();

        return endpoints;
    }
}
