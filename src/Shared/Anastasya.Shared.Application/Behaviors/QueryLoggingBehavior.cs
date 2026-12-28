using System.Diagnostics;
using Anastasya.Shared.Domain.Results;
using Cortex.Mediator.Queries;
using Microsoft.Extensions.Logging;

namespace Anastasya.Shared.Application.Behaviors;

internal sealed class QueryLoggingBehavior<TQuery, TResponse> : IQueryPipelineBehavior<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
    where TResponse : Result
{
    private readonly ILogger<QueryLoggingBehavior<TQuery, TResponse>> _logger;

    public QueryLoggingBehavior(ILogger<QueryLoggingBehavior<TQuery, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TQuery query,
        QueryHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var start = Stopwatch.GetTimestamp();
        var response = await next();
        _logger.LogOutcome(typeof(TQuery).Name, response, start);

        return response;
    }
}
