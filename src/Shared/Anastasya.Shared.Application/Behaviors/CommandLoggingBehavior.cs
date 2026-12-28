using System.Diagnostics;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Commands;
using Microsoft.Extensions.Logging;

namespace Anastasya.Shared.Application.Behaviors;

// Logs the name and outcome only, never the command itself: it may contain a password or token.
// Exceptions are logged once by the exception handler
internal sealed class CommandLoggingBehavior<TCommand, TResponse> : ICommandPipelineBehavior<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
    where TResponse : Result
{
    private readonly ILogger<CommandLoggingBehavior<TCommand, TResponse>> _logger;

    public CommandLoggingBehavior(ILogger<CommandLoggingBehavior<TCommand, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TCommand command,
        CommandHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var start = Stopwatch.GetTimestamp();
        var response = await next();
        _logger.LogOutcome(typeof(TCommand).Name, response, start);

        return response;
    }
}
