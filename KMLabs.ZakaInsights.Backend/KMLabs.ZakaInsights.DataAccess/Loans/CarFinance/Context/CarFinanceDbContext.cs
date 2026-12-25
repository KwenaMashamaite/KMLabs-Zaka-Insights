using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Configurations;
using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;
using KMLabs.ZakaInsights.DataAccess.Security;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Context;

/// <summary>Stores imported vehicle finance agreements and statements independently of the source PDF.</summary>
public sealed class CarFinanceDbContext : DbContext
{
    private readonly IDataEncryptor _encryptor;

    /// <summary>Initializes the vehicle finance context.</summary>
    /// <param name="options">The database context configuration.</param>
    /// <param name="encryptor">The service used to protect sensitive finance values at rest.</param>
    public CarFinanceDbContext(DbContextOptions<CarFinanceDbContext> options, IDataEncryptor encryptor) : base(options)
    {
        _encryptor = encryptor;
    }

    /// <summary>Gets the owner-specific finance agreements.</summary>
    public DbSet<CarFinanceAccount> Accounts => Set<CarFinanceAccount>();
    /// <summary>Gets the imported agreement snapshots and reported balances.</summary>
    public DbSet<CarFinanceStatement> Statements => Set<CarFinanceStatement>();
    /// <summary>Gets the provider-reported transactions belonging to imported statements.</summary>
    public DbSet<CarFinanceTransaction> Transactions => Set<CarFinanceTransaction>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("loans_car_finance");
        modelBuilder.ApplyConfiguration(new CarFinanceAccountConfiguration());
        modelBuilder.ApplyConfiguration(new CarFinanceStatementConfiguration());
        modelBuilder.ApplyConfiguration(new CarFinanceTransactionConfiguration());
        EncryptedModelBuilderExtensions.ApplyDataEncryption(modelBuilder, _encryptor);
        base.OnModelCreating(modelBuilder);
    }
}
