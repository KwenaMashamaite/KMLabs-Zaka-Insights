using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Configurations;

/// <summary>
/// Configures Standard Bank petrol-card usage persistence.
/// </summary>
public sealed class StandardBankPetrolCardUsageConfiguration : IEntityTypeConfiguration<StandardBankPetrolCardUsage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StandardBankPetrolCardUsage> builder)
    {
        builder.ToTable("Usages");

        builder.HasKey(usage => usage.Id);

        builder.Property(usage => usage.Id)
            .UseIdentityByDefaultColumn();

        builder.Property(usage => usage.KilometresCovered)
            .IsRequired();

        builder.Property(usage => usage.LitresFuelled)
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(usage => usage.AverageLitresPer100Kilometres)
            .HasPrecision(12, 4)
            .IsRequired();

        builder.Property(usage => usage.AverageKilometresPerLitre)
            .HasPrecision(12, 4)
            .IsRequired();

        builder.HasIndex(usage => usage.StatementId)
            .IsUnique();
    }
}
