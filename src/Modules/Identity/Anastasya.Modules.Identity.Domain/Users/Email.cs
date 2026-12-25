using Anastasya.Shared.Domain.Entities;
using Anastasya.Shared.Domain.Results;

namespace Anastasya.Modules.Identity.Domain.Users;

public sealed record Email : ValueObject
{
    public const int MaxLength = 254;

    private Email(string value)
    {
        Value = value;
    }

    // Always trimmed and lowercase, so the same address cannot register twice with different casing
    public string Value { get; }

    // Checks the shape only. Whether the address exists can only be proven by sending a message to it
    public static Result<Email> Create(string? value)
    {
        var email = value?.Trim().ToLowerInvariant() ?? string.Empty;
        var parts = email.Split('@');

        var isValid = email.Length <= MaxLength
            && parts.Length == 2
            && parts[0].Length > 0
            && parts[1].Contains('.', StringComparison.Ordinal)
            && parts[1].Split('.').All(label => label.Length > 0)
            && !email.Any(c => char.IsWhiteSpace(c) || char.IsControl(c));

        return isValid ? new Email(email) : UserErrors.InvalidEmail;
    }

    public override string ToString() => Value;
}
