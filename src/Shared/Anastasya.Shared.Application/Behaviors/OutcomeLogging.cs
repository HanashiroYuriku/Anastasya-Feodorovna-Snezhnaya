using System.Diagnostics;
using Anastasya.Shared.Domain.Results;
using Microsoft.Extensions.Logging;

namespace Anastasya.Shared.Application.Behaviors;

internal static partial class OutcomeLogging
{
    public static void LogOutcome(this ILogger logger, string request, Result result, long startTimestamp)
    {
        var elapsedMs = (long)Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;
        if (result.IsSuccess)
        {
            Succeeded(logger, request, elapsedMs);
        }
        else
        {
            Failed(logger, request, result.Error.Code, elapsedMs);
        }
    }

    [LoggerMessage(LogLevel.Information, "{Request} succeeded in {ElapsedMs} ms")]
    private static partial void Succeeded(ILogger logger, string request, long elapsedMs);

    [LoggerMessage(LogLevel.Information, "{Request} failed with {ErrorCode} in {ElapsedMs} ms")]
    private static partial void Failed(ILogger logger, string request, string errorCode, long elapsedMs);
}
