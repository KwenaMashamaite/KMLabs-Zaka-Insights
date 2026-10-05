using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Configurations;

/// <summary>
/// Configures Standard Bank petrol-card transaction persistence.
/// </summary>
public sealed class StandardBankPetrolCardTransactionConfiguration : IEntityTypeConfiguration<StandardBankPetrolCardTransaction>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StandardBankPetrolCardTransaction> builder)
    {
        builder.ToTable("Transactions");

        builder.HasKey(transaction => transaction.Id);

        builder.Property(transaction => transaction.Id)
            .UseIdentityByDefaultColumn();

        builder.Property(transaction => transaction.TransactionDate)
            .IsRequired();

        builder.Property(transaction => transaction.Description)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(transaction => transaction.Merchant)
            .HasMaxLength(200);

        builder.Property(transaction => transaction.Town)
            .HasMaxLength(120);

        builder.Property(transaction => transaction.OilCompany)
            .HasMaxLength(80);

        builder.Property(transaction => transaction.Litres)
            .HasPrecision(12, 2);

        builder.Property(transaction => transaction.TotalAmount)
            .IsRequired();

        builder.Property(transaction => transaction.LitresPer100Kilometres)
            .HasPrecision(12, 4);

        builder.Property(transaction => transaction.KilometresPerLitre)
            .HasPrecision(12, 4);

        builder.HasIndex(transaction => new { transaction.StatementId, transaction.TransactionDate });
    }
}
