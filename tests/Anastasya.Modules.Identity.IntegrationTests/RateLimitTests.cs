using System.Net;
using Anastasya.Modules.Identity.IntegrationTests.Support;

namespace Anastasya.Modules.Identity.IntegrationTests;

public class RateLimitTests
{
    private readonly ApiFactory _api;

    public RateLimitTests(ApiFactory api)
    {
        _api = api;
    }

    [Fact]
    public async Task Login_OverTheLimit_Returns429WithRetryAfter()
    {
        await using var api = _api.WithWebHostBuilder(b => b.UseSetting("Identity:RateLimit:PermitLimit", "3"));
        var client = ApiFactory.CreateTestClient(api);
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginRaw()).StatusCode);
        }

        var response = await client.LoginRaw();

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.InRange(response.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);

        // Only password attempts are limited
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetMe(null)).StatusCode);
    }
}
