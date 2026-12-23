namespace Anastasya.Shared.Domain.Entities;

// Read-only on purpose: the values are stamped while saving, never by domain or application code
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; }
    Guid? CreatedBy { get; }
    DateTimeOffset? UpdatedAt { get; }
    Guid? UpdatedBy { get; }
}
