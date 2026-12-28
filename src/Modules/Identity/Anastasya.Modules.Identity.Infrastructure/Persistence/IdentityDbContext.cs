using Anastasya.Modules.Identity.Domain.Users;
using Anastasya.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Anastasya.Modules.Identity.Infrastructure.Persistence;

public sealed class IdentityDbContext : ModuleDbContext
{
    public const string SchemaName = "identity";

    public IdentityDbContext(DbContextOptions<IdentityDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    protected override string Schema => SchemaName;
}
