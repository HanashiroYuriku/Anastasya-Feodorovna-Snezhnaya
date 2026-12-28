using Anastasya.Modules.Identity.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Anastasya.Modules.Identity.Infrastructure.Authentication;

// PBKDF2-HMAC-SHA512 from ASP.NET Core. The iteration count is stored in each hash, so it can be raised later
internal sealed class PasswordHasher : IPasswordHasher
{
    private const int Iterations = 210_000;

    private static readonly object _unusedUser = new();

    private readonly PasswordHasher<object> _hasher =
        new(Options.Create(new PasswordHasherOptions { IterationCount = Iterations }));

    public string Hash(string password) => _hasher.HashPassword(_unusedUser, password);

    public bool Verify(string password, string passwordHash) =>
        _hasher.VerifyHashedPassword(_unusedUser, passwordHash, password) != PasswordVerificationResult.Failed;
}
