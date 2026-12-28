namespace Anastasya.Shared.Domain.Results;

// For failures the caller is expected to handle. Bugs and broken infrastructure still throw
public class Result : IFailureFactory<Result>
{
    private readonly Error? _error;

    protected Result(Error? error)
    {
        _error = error;
    }

    public bool IsSuccess => _error is null;
    public bool IsFailure => !IsSuccess;

    public Error Error => _error
        ?? throw new InvalidOperationException("A successful result has no error.");

    public static Result Success() => new(null);

    static Result IFailureFactory<Result>.Failure(Error error) => error;

    public static implicit operator Result(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }
}
