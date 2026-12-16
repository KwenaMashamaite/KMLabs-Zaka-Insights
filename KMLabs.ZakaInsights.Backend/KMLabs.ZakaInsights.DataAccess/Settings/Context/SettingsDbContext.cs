using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Security;
using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Settings.Context;

/// <summary>
/// Provides access to user-owned application preferences and applies encryption converters to
/// protected setting values.
/// </summary>
public sealed class SettingsDbContext : DbContext
{
    private readonly IDataEncryptor _dataEncryptor;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsDbContext"/> class.
    /// </summary>
    /// <param name="options">The configured database options.</param>
    /// <param name="dataEncryptor">The service used by encrypted property value conversions.</param>
    public SettingsDbContext(
        DbContextOptions<SettingsDbContext> options,
        IDataEncryptor dataEncryptor)
        : base(options)
    {
        _dataEncryptor = dataEncryptor;
    }

    /// <summary>
    /// Gets the user-specific application settings.
    /// </summary>
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();

    /// <summary>Gets the application-wide Financial Chat provider override.</summary>
    public DbSet<FinancialChatProviderSetting> FinancialChatProviderSettings => Set<FinancialChatProviderSetting>();

    /// <summary>Gets daily content-free assistant usage.</summary>
    public DbSet<AiWorkloadUsage> AiWorkloadUsage => Set<AiWorkloadUsage>();

    /// <summary>Gets the recorded billing threshold crossings.</summary>
    public DbSet<AiBudgetThreshold> AiBudgetThresholds => Set<AiBudgetThreshold>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("settings");
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(SettingsDbContext).Assembly,
            type => type.Namespace != null && type.Namespace.Contains(".Settings."));
        modelBuilder.ApplyDataEncryption(_dataEncryptor);
        base.OnModelCreating(modelBuilder);
    }
}
