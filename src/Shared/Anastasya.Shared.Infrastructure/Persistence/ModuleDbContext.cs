using System.Linq.Expressions;
using Anastasya.Shared.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Anastasya.Shared.Infrastructure.Persistence;

// Base for every module's DbContext: one schema per module, and the conventions a module must not forget
public abstract class ModuleDbContext : DbContext
{
    public const string SoftDeleteFilter = "SoftDelete";

    protected ModuleDbContext(DbContextOptions options)
        : base(options)
    {
    }

    protected abstract string Schema { get; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            var type = entityType.ClrType;
            if (entityType.IsOwned() || entityType.BaseType is not null)
            {
                continue;
            }

            if (type.IsAssignableTo(typeof(Entity<Guid>)))
            {
                // UUIDs are set in the constructor. Otherwise EF takes a new child with an id for an existing row
                // and sends an UPDATE instead of an INSERT
                modelBuilder.Entity(type).Property(nameof(Entity<Guid>.Id)).ValueGeneratedNever();
            }

            if (type.IsAssignableTo(typeof(IAggregateRoot)))
            {
                modelBuilder.Entity(type).Ignore(nameof(IAggregateRoot.DomainEvents));
            }

            if (type.IsAssignableTo(typeof(ISoftDeletable)))
            {
                modelBuilder.Entity(type).HasQueryFilter(SoftDeleteFilter, NotDeleted(type));
            }
        }
    }

    private static LambdaExpression NotDeleted(Type type)
    {
        var entity = Expression.Parameter(type, "e");
        var isDeleted = Expression.Property(entity, nameof(ISoftDeletable.IsDeleted));

        return Expression.Lambda(Expression.Not(isDeleted), entity);
    }
}
