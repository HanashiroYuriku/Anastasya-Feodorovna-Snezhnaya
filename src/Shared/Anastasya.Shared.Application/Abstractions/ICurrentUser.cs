namespace Anastasya.Shared.Application.Abstractions;

public interface ICurrentUser
{
    // Null for anonymous requests and background work
    Guid? Id { get; }
}
