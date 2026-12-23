using Anastasya.Shared.Application.Abstractions;
using Anastasya.Shared.Infrastructure.Http;
using Anastasya.Shared.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Anastasya.Shared.Infrastructure;

public static class SharedInfrastructure
{
    public static IServiceCollection AddSharedInfrastructure(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.Configure<ExceptionHandlerOptions>(options => options.StatusCodeSelector = StatusCodeFor);

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<AuditInterceptor>();

        return services;
    }

    // Must run before anything that can fail, so put it first in the pipeline
    public static IApplicationBuilder UseSharedErrorHandling(this IApplicationBuilder app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        return app;
    }

    private static int StatusCodeFor(Exception exception) => exception switch
    {
        BadHttpRequestException badRequest => badRequest.StatusCode,
        DbUpdateConcurrencyException => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError,
    };
}
