using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Security;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;

/// <summary>
/// Provides persistence for Standard Bank petrol cards, statements, vehicles, usage totals and transactions.
/// </summary>
public sealed class StandardBankPetrolCardDbContext : DbContext
{
    private readonly IDataEncryptor _dataEncryptor;

    /// <summary>
    /// Initializes a new instance of the <see cref="StandardBankPetrolCardDbContext"/> class.
    /// </summary>
    /// <param name="options">The options used to configure the database context.</param>
    /// <param name="dataEncryptor">The service that protects sensitive stored values.</param>
    public StandardBankPetrolCardDbContext(
        DbContextOptions<StandardBankPetrolCardDbContext> options,
        IDataEncryptor dataEncryptor)
        : base(options)
    {
        _dataEncryptor = dataEncryptor;
    }

    /// <summary>
    /// Gets the configured Standard Bank petrol cards.
    /// </summary>
    public DbSet<StandardBankPetrolCard> PetrolCards => Set<StandardBankPetrolCard>();

    /// <summary>
    /// Gets the imported Standard Bank petrol-card statements.
    /// </summary>
    public DbSet<StandardBankPetrolCardStatement> Statements => Set<StandardBankPetrolCardStatement>();

    /// <summary>
    /// Gets the Standard Bank statement vehicle information.
    /// </summary>
    public DbSet<StandardBankPetrolCardVehicle> Vehicles => Set<StandardBankPetrolCardVehicle>();

    /// <summary>
    /// Gets the provider-calculated Standard Bank petrol-card usage totals.
    /// </summary>
    public DbSet<StandardBankPetrolCardUsage> Usages => Set<StandardBankPetrolCardUsage>();

    /// <summary>
    /// Gets the imported Standard Bank petrol-card transactions.
    /// </summary>
    public DbSet<StandardBankPetrolCardTransaction> Transactions => Set<StandardBankPetrolCardTransaction>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("benefits");

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(StandardBankPetrolCardDbContext).Assembly,
            type => type.Namespace != null &&
                type.Namespace.Contains("Benefits.PetrolCard.StandardBank"));

        modelBuilder.ApplyDataEncryption(_dataEncryptor);

        base.OnModelCreating(modelBuilder);
    }
}
