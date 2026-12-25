using Anastasya.Modules.Identity.Domain.Users;

namespace Anastasya.Modules.Identity.Domain.Tests;

public abstract class UserTestBase
{
    protected const string Password = "correct-password";

    protected static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    protected static readonly DateTimeOffset Expiry = Now.AddDays(7);

    protected static IPasswordHasher Hasher { get; } = new FakeHasher();

    protected static User NewUser() =>
        User.Register(Email.Create("user@example.com").Value, "Anastasya", Password, Hasher).Value;

    private sealed class FakeHasher : IPasswordHasher
    {
        public string Hash(string password) => "hashed:" + password;

        public bool Verify(string password, string passwordHash) => Hash(password) == passwordHash;
    }
}
