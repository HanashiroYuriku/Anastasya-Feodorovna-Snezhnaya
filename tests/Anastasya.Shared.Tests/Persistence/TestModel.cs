using Anastasya.Shared.Application.Abstractions;
using Anastasya.Shared.Domain.Entities;
using Anastasya.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Anastasya.Shared.Tests.Persistence;

internal sealed record Address(string City) : ValueObject;

internal sealed class Note : Entity
{
    public string Text { get; private set; } = "note";
}

internal sealed class LogEntry : Entity<long>;

internal sealed class Country : AggregateRoot<string>
{
    public Country(string id)
        : base(id)
    {
    }
}

internal sealed class Customer : AggregateRoot, ISoftDeletable
{
    private readonly List<Note> _notes = [];

    private Customer()
    {
    }

    public Customer(string name, string city)
    {
        Name = name;
        Address = new Address(city);
    }

    public string Name { get; private set; } = null!;
    public Address Address { get; private set; } = null!;
    public IReadOnlyCollection<Note> Notes => _notes;
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    public void Rename(string name) => Name = name;

    public void AddNote() => _notes.Add(new Note());
}

internal sealed class TestDbContext : ModuleDbContext
{
    public TestDbContext(DbContextOptions<TestDbContext> options)
        : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<LogEntry> LogEntries => Set<LogEntry>();
    public DbSet<Country> Countries => Set<Country>();

    protected override string Schema => "test";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>().OwnsOne(c => c.Address);
        base.OnModelCreating(modelBuilder);
    }
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public Guid? Id { get; set; }
}

internal sealed class FakeTime : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}
