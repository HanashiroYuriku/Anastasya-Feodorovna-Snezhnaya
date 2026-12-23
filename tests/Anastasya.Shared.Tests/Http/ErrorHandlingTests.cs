using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Anastasya.Shared.Domain.Results;
using Anastasya.Shared.Infrastructure;
using Anastasya.Shared.Infrastructure.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;

namespace Anastasya.Shared.Tests.Http;

public sealed class ErrorHandlingTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        // Development is the strictest case: it is where ASP.NET Core would otherwise expose exception details
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        builder.Services.AddSharedInfrastructure();

        _app = builder.Build();
        _app.UseSharedErrorHandling();
        _app.MapGet("/error/{type}", (ErrorType type) => new Error(type, "some.code", "Some message.").ToProblem());
        _app.MapGet("/throw", string () => throw new InvalidOperationException("secret detail"));
        _app.MapPost("/body", (Payload payload) => payload);

        await _app.StartAsync(Ct);
        _client = _app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    [Theory]
    [InlineData(ErrorType.Validation, HttpStatusCode.BadRequest)]
    [InlineData(ErrorType.Unauthorized, HttpStatusCode.Unauthorized)]
    [InlineData(ErrorType.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData(ErrorType.NotFound, HttpStatusCode.NotFound)]
    [InlineData(ErrorType.Conflict, HttpStatusCode.Conflict)]
    public async Task Error_BecomesProblemWithMatchingStatus(ErrorType type, HttpStatusCode expected)
    {
        var response = await _client.GetAsync($"/error/{type}", Ct);

        var problem = await AssertProblem(response, expected);
        Assert.Equal("some.code", problem.GetProperty("code").GetString());
        Assert.Equal("Some message.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task UnhandledException_Returns500WithoutDetails()
    {
        var response = await _client.GetAsync("/throw", Ct);

        var problem = await AssertProblem(response, HttpStatusCode.InternalServerError);
        Assert.DoesNotContain("secret detail", problem.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task MalformedJson_Returns400()
    {
        using var content = new StringContent("{ not json", Encoding.UTF8, "application/json");

        await AssertProblem(await _client.PostAsync("/body", content, Ct), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UnknownRoute_Returns404Problem()
    {
        await AssertProblem(await _client.GetAsync("/missing", Ct), HttpStatusCode.NotFound);
    }

    private static async Task<JsonElement> AssertProblem(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    private sealed record Payload(string Name);
}
