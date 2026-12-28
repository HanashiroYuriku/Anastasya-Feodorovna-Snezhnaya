using Anastasya.Shared.Domain.Results;
using Microsoft.AspNetCore.Http;

namespace Anastasya.Shared.Infrastructure.Http;

public static class ErrorResults
{
    // RFC 7807 response, with the error code added so clients do not have to parse the message
    public static IResult ToProblem(this Error error)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => throw new ArgumentOutOfRangeException(nameof(error), error.Type, "Unknown error type."),
        };

        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        if (error.Fields is not null)
        {
            extensions["errors"] = error.Fields;
        }

        return Results.Problem(statusCode: status, detail: error.Message, extensions: extensions);
    }
}
