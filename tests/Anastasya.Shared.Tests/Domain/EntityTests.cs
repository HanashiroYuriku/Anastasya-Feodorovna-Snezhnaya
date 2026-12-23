using Anastasya.Shared.Domain.Entities;

namespace Anastasya.Shared.Tests.Domain;

public class EntityTests
{
    [Fact]
    public void Equals_DifferentInstances_AreNotEqual()
    {
        Assert.NotEqual(new Sample(), new Sample());
    }

    [Fact]
    public void Raise_CollectsEventsUntilCleared()
    {
        var sample = new Sample();

        sample.DoSomething();
        Assert.Single(sample.DomainEvents);

        sample.ClearDomainEvents();
        Assert.Empty(sample.DomainEvents);
    }

    private sealed class Sample : AggregateRoot
    {
        public void DoSomething() => Raise(new SomethingDone(DateTimeOffset.UnixEpoch));
    }

    private sealed record SomethingDone(DateTimeOffset OccurredAt) : IDomainEvent;
}
