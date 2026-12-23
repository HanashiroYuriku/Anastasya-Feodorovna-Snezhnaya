using Anastasya.Shared.Domain.Results;

namespace Anastasya.Shared.Tests.Domain;

public class ResultTests
{
    private static readonly Error _error = Error.NotFound("thing.not_found", "Thing not found.");

    [Fact]
    public void Success_HasNoError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.Throws<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void Value_OnSuccess_ReturnsValue()
    {
        Result<int> result = 5;

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value);
    }

    [Fact]
    public void Value_OnFailure_Throws()
    {
        Result<int> result = _error;

        Assert.True(result.IsFailure);
        Assert.Equal(_error, result.Error);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}
