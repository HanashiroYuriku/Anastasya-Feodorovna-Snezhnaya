using Anastasya.Shared.Domain.Entities;

namespace Anastasya.Modules.Identity.Domain.Users;

// Part of the User aggregate: only User creates or changes it
public sealed class RefreshToken : Entity
{
    private RefreshToken()
    {
    }

    internal RefreshToken(string tokenHash, DateTimeOffset expiresAt)
    {
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
    }

    // Only the hash is kept, so a leaked database does not leak usable sessions
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;

    public bool IsActive(DateTimeOffset now) => UsedAt is null && RevokedAt is null && !IsExpired(now);

    internal void MarkUsed(DateTimeOffset now) => UsedAt = now;

    internal void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
