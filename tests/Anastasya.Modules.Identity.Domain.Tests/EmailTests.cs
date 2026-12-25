using Anastasya.Modules.Identity.Domain.Users;

namespace Anastasya.Modules.Identity.Domain.Tests;

public class EmailTests
{
    [Fact]
    public void Create_NormalizesCaseAndSpaces()
    {
        var email = Email.Create("  Tsaritsa@Snezhnaya.COM ").Value;

        Assert.Equal("tsaritsa@snezhnaya.com", email.Value);
        Assert.Equal(Email.Create("tsaritsa@snezhnaya.com").Value, email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("plain")]
    [InlineData("@domain.com")]
    [InlineData("name@")]
    [InlineData("name@domain")]
    [InlineData("name@domain.")]
    [InlineData("name@.com")]
    [InlineData("a@b@c.com")]
    [InlineData("na me@domain.com")]
    [InlineData("name@domain.com\nbcc:x")]
    public void Create_InvalidShape_Fails(string? value)
    {
        Assert.Equal(UserErrors.InvalidEmail, Email.Create(value).Error);
    }

    [Fact]
    public void Create_TooLong_Fails()
    {
        var value = new string('a', Email.MaxLength) + "@domain.com";

        Assert.Equal(UserErrors.InvalidEmail, Email.Create(value).Error);
    }
}
