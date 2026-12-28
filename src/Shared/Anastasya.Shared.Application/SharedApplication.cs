using Anastasya.Shared.Application.Behaviors;
using Cortex.Mediator.Commands;
using Cortex.Mediator.DependencyInjection;
using Cortex.Mediator.Queries;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Anastasya.Shared.Application;

public static class SharedApplication
{
    // Registers the handlers and validators in the assembly of TMarker. Every module calls this once
    public static IServiceCollection AddModuleApplication<TMarker>(this IServiceCollection services)
    {
        services.AddCortexMediator([typeof(TMarker)]);
        services.AddValidatorsFromAssemblyContaining<TMarker>(includeInternalTypes: true);

        // Logging first, so it also sees validation failures. TryAdd keeps a second module from doubling them
        services.TryAddEnumerable(
        [
            ServiceDescriptor.Transient(typeof(ICommandPipelineBehavior<,>), typeof(CommandLoggingBehavior<,>)),
            ServiceDescriptor.Transient(typeof(ICommandPipelineBehavior<,>), typeof(ValidationBehavior<,>)),
            ServiceDescriptor.Transient(typeof(IQueryPipelineBehavior<,>), typeof(QueryLoggingBehavior<,>)),
        ]);

        return services;
    }
}
