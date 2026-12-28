using Anastasya.Shared.Domain.Entities;
using Anastasya.Shared.Domain.Results;

namespace Anastasya.Modules.Identity.Domain.Users;

public sealed class User : AggregateRoot, ISoftDeletable
{
    public const int MaxFullNameLength = 100;
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly List<RefreshToken> _refreshTokens = [];

    private User()
    {
    }

    public Email Email { get; private set; } = null!;
    public string FullName { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public Role Role { get; private set; }
    public int FailedLoginCount { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    // One token per logged-in device, plus used and revoked ones until they expire
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    // New users never start as admin: that takes an explicit ChangeRole
    public static Result<User> Register(Email email, string? fullName, string? password, IPasswordHasher hasher)
    {
        var name = NormalizeFullName(fullName);
        if (name.IsFailure)
        {
            return name.Error;
        }

        if (!IsAcceptablePassword(password))
        {
            return UserErrors.InvalidPassword;
        }

        return new User
        {
            Email = email,
            FullName = name.Value,
            PasswordHash = hasher.Hash(password!),
            Role = Role.User,
        };
    }

    public Result UpdateProfile(string? fullName)
    {
        var name = NormalizeFullName(fullName);
        if (name.IsFailure)
        {
            return name.Error;
        }

        FullName = name.Value;
        return Result.Success();
    }

    // Without any admin left, nobody could appoint a new one
    public Result ChangeRole(Role role, bool otherAdminExists)
    {
        if (Role == Role.Admin && role != Role.Admin && !otherAdminExists)
        {
            return UserErrors.LastAdmin;
        }

        Role = role;
        return Result.Success();
    }

    public Result CheckCanBeDeleted(bool otherAdminExists) =>
        Role == Role.Admin && !otherAdminExists ? UserErrors.LastAdmin : Result.Success();

    // A failed login changes the user too: save it, or the lockout never triggers
    public Result Login(string password, IPasswordHasher hasher, DateTimeOffset now)
    {
        if (now < LockedUntil)
        {
            return UserErrors.LockedOut;
        }

        if (!hasher.Verify(password, PasswordHash))
        {
            RecordFailedLogin(now);
            return UserErrors.InvalidCredentials;
        }

        FailedLoginCount = 0;
        LockedUntil = null;
        return Result.Success();
    }

    // Changing the password logs out every device, in case the old password was known to someone else
    public Result ChangePassword(
        string currentPassword,
        string? newPassword,
        IPasswordHasher hasher,
        DateTimeOffset now)
    {
        if (!hasher.Verify(currentPassword, PasswordHash))
        {
            return UserErrors.WrongCurrentPassword;
        }

        if (!IsAcceptablePassword(newPassword))
        {
            return UserErrors.InvalidPassword;
        }

        PasswordHash = hasher.Hash(newPassword!);
        RevokeAllSessions(now);
        return Result.Success();
    }

    public void StartSession(string tokenHash, DateTimeOffset now, DateTimeOffset expiresAt)
    {
        _refreshTokens.RemoveAll(t => t.IsExpired(now));
        _refreshTokens.Add(new RefreshToken(tokenHash, expiresAt));
    }

    // Each token works once and is replaced by a new one. A failure may have revoked sessions: save it too
    public Result RefreshSession(
        string tokenHash,
        string newTokenHash,
        DateTimeOffset now,
        DateTimeOffset newExpiresAt)
    {
        var token = _refreshTokens.Find(t => t.TokenHash == tokenHash);
        if (token is null || token.RevokedAt is not null || token.IsExpired(now))
        {
            return UserErrors.InvalidRefreshToken;
        }

        if (token.UsedAt is not null)
        {
            // Two parties hold the same token, so one of them stole it, and there is no way to tell which
            RevokeAllSessions(now);
            return UserErrors.InvalidRefreshToken;
        }

        token.MarkUsed(now);
        StartSession(newTokenHash, now, newExpiresAt);
        return Result.Success();
    }

    // Logging out twice is harmless, so an unknown token is not an error
    public void EndSession(string tokenHash, DateTimeOffset now) =>
        _refreshTokens.Find(t => t.TokenHash == tokenHash)?.Revoke(now);

    // Used tokens are revoked as well: replaying one again must not log out sessions started after this
    public void RevokeAllSessions(DateTimeOffset now) => _refreshTokens.ForEach(t => t.Revoke(now));

    private void RecordFailedLogin(DateTimeOffset now)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= MaxFailedLogins)
        {
            LockedUntil = now + LockoutDuration;
            FailedLoginCount = 0;
        }
    }

    private static Result<string> NormalizeFullName(string? fullName)
    {
        var name = fullName?.Trim() ?? string.Empty;
        return name.Length is > 0 and <= MaxFullNameLength ? name : UserErrors.InvalidFullName;
    }

    private static bool IsAcceptablePassword(string? password) =>
        !string.IsNullOrWhiteSpace(password)
        && password.Length is >= MinPasswordLength and <= MaxPasswordLength;
}
