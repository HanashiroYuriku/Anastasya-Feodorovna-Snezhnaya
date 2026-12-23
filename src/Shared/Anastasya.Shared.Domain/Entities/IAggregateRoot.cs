namespace Anastasya.Shared.Domain.Entities;

// Lets infrastructure handle every aggregate without knowing its id type
public interface IAggregateRoot
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }

    void ClearDomainEvents();
}
