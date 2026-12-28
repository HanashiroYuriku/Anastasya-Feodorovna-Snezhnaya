using Anastasya.Modules.Identity.Domain.Users;

namespace Anastasya.Modules.Identity.Domain.Tests;

public class UserAccountTests : UserTestBase
{
    private static readonly Email _email = Email.Create("user@example.com").Value;

    [Fact]
    public void Register_HashesPasswordAndStartsAsUser()
    {
        var user = User.Register(_email, "  Anastasya  ", Password, Hasher).Value;

        Assert.Equal("Anastasya", user.FullName);
        Assert.Equal(Hasher.Hash(Password), user.PasswordHash);
        Assert.Equal(Role.User, user.Role);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Register_WithoutName_Fails(string? name)
    {
        Assert.Equal(UserErrors.InvalidFullName, User.Register(_email, name, Password, Hasher).Error);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("        ", false)]
    [InlineData("1234567", false)]
    [InlineData("12345678", true)]
    public void Register_ChecksPasswordLength(string? password, bool accepted)
    {
        Assert.Equal(accepted, User.Register(_email, "Anastasya", password, Hasher).IsSuccess);
    }

    [Fact]
    public void UpdateProfile_InvalidName_KeepsOldName()
    {
        var user = NewUser();

        Assert.Equal(UserErrors.InvalidFullName, user.UpdateProfile(new string('a', User.MaxFullNameLength + 1)).Error);
        Assert.Equal("Anastasya", user.FullName);
    }

    [Fact]
    public void LastAdmin_CannotBeDemotedOrDeleted()
    {
        var admin = NewUser();
        Assert.True(admin.ChangeRole(Role.Admin, otherAdminExists: false).IsSuccess);

        Assert.Equal(UserErrors.LastAdmin, admin.ChangeRole(Role.User, otherAdminExists: false).Error);
        Assert.Equal(UserErrors.LastAdmin, admin.CheckCanBeDeleted(otherAdminExists: false).Error);
        Assert.Equal(Role.Admin, admin.Role);

        Assert.True(admin.CheckCanBeDeleted(otherAdminExists: true).IsSuccess);
        Assert.True(admin.ChangeRole(Role.User, otherAdminExists: true).IsSuccess);
        Assert.Equal(Role.User, admin.Role);
    }

    [Fact]
    public void ChangePassword_ReplacesPasswordAndEndsEverySession()
    {
        var user = NewUser();
        user.StartSession("phone", Now, Expiry);
        user.StartSession("laptop", Now, Expiry);

        Assert.True(user.ChangePassword(Password, "new-password", Hasher, Now).IsSuccess);

        Assert.True(user.Login("new-password", Hasher, Now).IsSuccess);
        Assert.DoesNotContain(user.RefreshTokens, t => t.IsActive(Now));
    }

    [Fact]
    public void ChangePassword_WrongCurrentPassword_ChangesNothing()
    {
        var user = NewUser();
        user.StartSession("phone", Now, Expiry);

        Assert.Equal(UserErrors.WrongCurrentPassword, user.ChangePassword("wrong", "new-password", Hasher, Now).Error);

        Assert.True(user.Login(Password, Hasher, Now).IsSuccess);
        Assert.Contains(user.RefreshTokens, t => t.IsActive(Now));
    }
}
