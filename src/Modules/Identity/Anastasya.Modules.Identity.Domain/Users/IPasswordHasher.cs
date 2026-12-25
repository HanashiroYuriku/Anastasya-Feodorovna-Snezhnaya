namespace Anastasya.Modules.Identity.Domain.Users;

// Passed into User methods, so a password cannot be stored or accepted without going through the user's rules
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string passwordHash);
}
