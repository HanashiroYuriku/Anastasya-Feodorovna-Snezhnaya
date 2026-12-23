using Anastasya.Shared.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Anastasya.Shared.Tests.Persistence;

public sealed class PersistenceTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly FakeCurrentUser _user = new() { Id = Guid.NewGuid() };
    private readonly FakeTime _time = new();

    public PersistenceTests()
    {
        _connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task Add_StampsCreatedOnly()
    {
        await SaveNewCustomer();

        await using var context = CreateContext();
        var customer = await context.Customers.SingleAsync(Ct);

        Assert.Equal(_time.Now, customer.CreatedAt);
        Assert.Equal(_user.Id, customer.CreatedBy);
        Assert.Null(customer.UpdatedAt);
        Assert.Null(customer.UpdatedBy);
    }

    [Fact]
    public async Task Update_StampsUpdatedAndKeepsCreated()
    {
        await SaveNewCustomer();
        var createdAt = _time.Now;
        var createdBy = _user.Id;
        _time.Now = createdAt.AddDays(1);
        _user.Id = Guid.NewGuid();

        await using (var context = CreateContext())
        {
            (await context.Customers.SingleAsync(Ct)).Rename("Renamed");
            await context.SaveChangesAsync(Ct);
        }

        await using var check = CreateContext();
        var customer = await check.Customers.SingleAsync(Ct);
        Assert.Equal(createdAt, customer.CreatedAt);
        Assert.Equal(createdBy, customer.CreatedBy);
        Assert.Equal(_time.Now, customer.UpdatedAt);
        Assert.Equal(_user.Id, customer.UpdatedBy);
    }

    [Fact]
    public async Task Remove_SoftDeletable_HidesRowButKeepsItsData()
    {
        await SaveNewCustomer();

        await using (var context = CreateContext())
        {
            context.Customers.Remove(await context.Customers.SingleAsync(Ct));
            await context.SaveChangesAsync(Ct);
        }

        await using var check = CreateContext();
        Assert.Empty(await check.Customers.ToListAsync(Ct));

        var deleted = await check.Customers
            .IgnoreQueryFilters([ModuleDbContext.SoftDeleteFilter])
            .SingleAsync(Ct);
        Assert.True(deleted.IsDeleted);
        Assert.Equal(_time.Now, deleted.DeletedAt);
        Assert.Equal(_user.Id, deleted.UpdatedBy);
        Assert.Equal("Moscow", deleted.Address.City);
    }

    [Fact]
    public async Task AddChild_ToLoadedAggregate_InsertsIt()
    {
        await SaveNewCustomer();

        await using (var context = CreateContext())
        {
            (await context.Customers.SingleAsync(Ct)).AddNote();
            await context.SaveChangesAsync(Ct);
        }

        await using var check = CreateContext();
        Assert.Single((await check.Customers.Include(c => c.Notes).SingleAsync(Ct)).Notes);
    }

    [Fact]
    public async Task LongId_IsGeneratedByDatabase()
    {
        await using var context = CreateContext();
        var first = new LogEntry();
        var second = new LogEntry();
        Assert.NotEqual(first, second);

        context.LogEntries.AddRange(first, second);
        await context.SaveChangesAsync(Ct);

        Assert.NotEqual(0, first.Id);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public async Task StringId_IsKeptAndAggregateIsAudited()
    {
        await using (var context = CreateContext())
        {
            context.Countries.Add(new Country("ID"));
            await context.SaveChangesAsync(Ct);
        }

        await using var check = CreateContext();
        var country = await check.Countries.SingleAsync(Ct);
        Assert.Equal("ID", country.Id);
        Assert.Equal(_time.Now, country.CreatedAt);
        Assert.Equal(new Country("ID"), country);
    }

    private async Task SaveNewCustomer()
    {
        await using var context = CreateContext();
        context.Customers.Add(new Customer("Anastasya", "Moscow"));
        await context.SaveChangesAsync(Ct);
    }

    private TestDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(new AuditInterceptor(_user, _time))
            .Options);
}
