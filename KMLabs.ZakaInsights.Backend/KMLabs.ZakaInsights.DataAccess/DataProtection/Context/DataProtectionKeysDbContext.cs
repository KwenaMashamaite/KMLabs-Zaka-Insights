using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.DataProtection.Context;

/// <summary>
/// Stores ASP.NET Core Data Protection key-ring entries independently of application data.
/// </summary>
public sealed class DataProtectionKeysDbContext : DbContext, IDataProtectionKeyContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataProtectionKeysDbContext"/> class.
    /// </summary>
    /// <param name="options">The configured database options.</param>
    public DataProtectionKeysDbContext(DbContextOptions<DataProtectionKeysDbContext> options)
        : base(options)
    {
    }

    /// <inheritdoc />
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("security");
        base.OnModelCreating(modelBuilder);
    }
}
