namespace Anastasya.Shared.Domain.Entities;

// Opt-in per entity. Implement with private setters: removing the entity marks it deleted and hides it from queries
public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTimeOffset? DeletedAt { get; }
}
