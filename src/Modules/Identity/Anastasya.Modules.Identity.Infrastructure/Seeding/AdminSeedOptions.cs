namespace Anastasya.Modules.Identity.Infrastructure.Seeding;

// Never commit the password: set it with the environment variable Identity__AdminSeed__Password
public sealed class AdminSeedOptions
{
    public const string SectionName = "Identity:AdminSeed";

    public string Email { get; init; } = string.Empty;
    public string FullName { get; init; } = "Administrator";
    public string Password { get; init; } = string.Empty;
}
