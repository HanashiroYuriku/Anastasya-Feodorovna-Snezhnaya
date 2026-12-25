using Anastasya.Modules.Identity.Domain.Users;

namespace Anastasya.Modules.Identity.Domain.Tests;

public class UserSessionTests : UserTestBase
{
    [Fact]
    public void RefreshSession_ReplacesTheTokenAndLeavesOtherDevicesAlone()
    {
        var user = NewUser();
        user.StartSession("phone", Now, Expiry);
        user.StartSession("laptop", Now, Expiry);

        Assert.True(user.RefreshSession("phone", "phone-2", Now, Expiry).IsSuccess);

        Assert.Equal(["laptop", "phone-2"], ActiveTokens(user));
    }

    [Fact]
    public void RefreshSession_ReusedToken_RevokesEverySession()
    {
        var user = NewUser();
        user.StartSession("phone", Now, Expiry);
        user.StartSession("laptop", Now, Expiry);
        user.RefreshSession("phone", "phone-2", Now, Expiry);

        Assert.Equal(UserErrors.InvalidRefreshToken, user.RefreshSession("phone", "stolen", Now, Expiry).Error);

        Assert.Empty(ActiveTokens(user));
    }

    [Fact]
    public void RefreshSession_ReusedTokenAgain_KeepsSessionsStartedLater()
    {
        var user = NewUser();
        user.StartSession("phone", Now, Expiry);
        user.RefreshSession("phone", "phone-2", Now, Expiry);
        user.RefreshSession("phone", "stolen", Now, Expiry);
        user.StartSession("new-login", Now, Expiry);

        Assert.True(user.RefreshSession("phone", "stolen", Now, Expiry).IsFailure);

        Assert.Equal(["new-login"], ActiveTokens(user));
    }

    [Fact]
    public void RefreshSession_UnknownOrExpiredToken_Fails()
    {
        var user = NewUser();
        user.StartSession("phone", Now, Expiry);

        Assert.Equal(UserErrors.InvalidRefreshToken, user.RefreshSession("unknown", "x", Now, Expiry).Error);
        Assert.Equal(
            UserErrors.InvalidRefreshToken,
            user.RefreshSession("phone", "x", Expiry, Expiry.AddDays(7)).Error);
    }

    [Fact]
    public void EndSession_EndsOnlyThatDevice()
    {
        var user = NewUser();
        user.StartSession("phone", Now, Expiry);
        user.StartSession("laptop", Now, Expiry);

        user.EndSession("phone", Now);

        Assert.Equal(["laptop"], ActiveTokens(user));
        Assert.True(user.RefreshSession("phone", "x", Now, Expiry).IsFailure);
        Assert.Equal(["laptop"], ActiveTokens(user));
    }

    [Fact]
    public void StartSession_RemovesExpiredTokens()
    {
        var user = NewUser();
        user.StartSession("old", Now, Expiry);

        user.StartSession("new", Expiry, Expiry.AddDays(7));

        Assert.Equal("new", Assert.Single(user.RefreshTokens).TokenHash);
    }

    private static List<string> ActiveTokens(User user) =>
        user.RefreshTokens.Where(t => t.IsActive(Now)).Select(t => t.TokenHash).Order().ToList();
}
