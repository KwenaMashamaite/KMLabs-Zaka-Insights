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
    public CarFinanceDbContext(DbContextOptions<CarFinanceDbContext> options, IDataEncryptor encryptor) : base(options)
    {
        _encryptor = encryptor;
    }

    public DbSet<CarFinanceAccount> Accounts => Set<CarFinanceAccount>();
    public DbSet<CarFinanceStatement> Statements => Set<CarFinanceStatement>();
    public DbSet<CarFinanceTransaction> Transactions => Set<CarFinanceTransaction>();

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
