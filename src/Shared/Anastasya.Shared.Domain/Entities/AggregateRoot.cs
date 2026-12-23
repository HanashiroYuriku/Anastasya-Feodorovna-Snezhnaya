namespace Anastasya.Shared.Domain.Entities;

// The only kind of entity that is loaded and saved directly. Everything inside it changes through its methods
public abstract class AggregateRoot<TId> : Entity<TId>, IAggregateRoot, IAuditable
    where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected AggregateRoot()
    {
    }

    protected AggregateRoot(TId id)
        : base(id)
    {
    }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
}

public abstract class AggregateRoot : AggregateRoot<Guid>
{
    protected AggregateRoot()
        : base(Guid.CreateVersion7())
    {
    }
}
