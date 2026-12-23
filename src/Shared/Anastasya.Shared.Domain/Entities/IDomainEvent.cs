namespace Anastasya.Shared.Domain.Entities;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
