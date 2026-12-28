namespace Anastasya.Shared.Domain.Results;

// Code is stable and meant for clients (e.g. "user.not_found"), Message is meant for people
public sealed record Error(ErrorType Type, string Code, string Message)
{
    // Messages per field name, for forms that show each message next to its input
    public IReadOnlyDictionary<string, string[]>? Fields { get; private init; }

    public static Error InvalidFields(IReadOnlyDictionary<string, string[]> fields) =>
        new(ErrorType.Validation, "validation.failed", "One or more fields are not valid.") { Fields = fields };

    public static Error Validation(string code, string message) => new(ErrorType.Validation, code, message);
    public static Error Unauthorized(string code, string message) => new(ErrorType.Unauthorized, code, message);
    public static Error Forbidden(string code, string message) => new(ErrorType.Forbidden, code, message);
    public static Error NotFound(string code, string message) => new(ErrorType.NotFound, code, message);
    public static Error Conflict(string code, string message) => new(ErrorType.Conflict, code, message);
}
