using Anastasya.Modules.Identity.Domain.Users;

namespace Anastasya.Modules.Identity.Domain.Tests;

public class UserLoginTests : UserTestBase
{
    [Fact]
    public void Login_BelowLimit_StillAcceptsCorrectPassword()
    {
        var user = NewUser();
        FailLogins(user, User.MaxFailedLogins - 1, Now);

        Assert.True(user.Login(Password, Hasher, Now).IsSuccess);
    }

    [Fact]
    public void Login_AtLimit_RejectsEvenTheCorrectPassword()
    {
        var user = NewUser();
        FailLogins(user, User.MaxFailedLogins, Now);

        Assert.Equal(UserErrors.LockedOut, user.Login(Password, Hasher, Now).Error);
    }

    [Fact]
    public void Login_AttemptsWhileLocked_DoNotExtendTheLock()
    {
        var user = NewUser();
        FailLogins(user, User.MaxFailedLogins, Now);
        FailLogins(user, 10, Now.AddMinutes(14));

        Assert.True(user.Login(Password, Hasher, Now + User.LockoutDuration).IsSuccess);
    }

    [Fact]
    public void Login_AfterLockExpires_CountsFromZeroAgain()
    {
        var user = NewUser();
        FailLogins(user, User.MaxFailedLogins, Now);
        var later = Now + User.LockoutDuration;
        FailLogins(user, User.MaxFailedLogins - 1, later);

        Assert.True(user.Login(Password, Hasher, later).IsSuccess);
    }

    [Fact]
    public void Login_Success_ResetsTheCounter()
    {
        var user = NewUser();
        FailLogins(user, User.MaxFailedLogins - 1, Now);
        user.Login(Password, Hasher, Now);
        FailLogins(user, User.MaxFailedLogins - 1, Now);

        Assert.True(user.Login(Password, Hasher, Now).IsSuccess);
    }

    private static void FailLogins(User user, int times, DateTimeOffset at)
    {
        for (var i = 0; i < times; i++)
        {
            Assert.True(user.Login("wrong", Hasher, at).IsFailure);
        }
    }
}
