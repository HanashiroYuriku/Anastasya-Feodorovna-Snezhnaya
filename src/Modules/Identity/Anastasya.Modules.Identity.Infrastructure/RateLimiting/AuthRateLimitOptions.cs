using System.ComponentModel.DataAnnotations;

namespace Anastasya.Modules.Identity.Infrastructure.RateLimiting;

public sealed class AuthRateLimitOptions
{
    public const string SectionName = "Identity:RateLimit";

    [Range(1, int.MaxValue)]
    public int PermitLimit { get; init; } = 10;

    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan Window { get; init; } = TimeSpan.FromMinutes(1);
}
