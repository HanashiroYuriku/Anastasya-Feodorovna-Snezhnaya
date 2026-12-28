namespace Anastasya.Shared.Domain.Results;

// Lets generic code, such as the validation behavior, create a failed Result or Result<T>
public interface IFailureFactory<TSelf>
    where TSelf : IFailureFactory<TSelf>
{
    static abstract TSelf Failure(Error error);
}
