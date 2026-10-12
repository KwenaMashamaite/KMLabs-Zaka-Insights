using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Configurations;

/// <summary>
/// Configures Standard Bank petrol-card statement persistence.
/// </summary>
public sealed class StandardBankPetrolCardStatementConfiguration : IEntityTypeConfiguration<StandardBankPetrolCardStatement>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StandardBankPetrolCardStatement> builder)
    {
        builder.ToTable("Statements");

        builder.HasKey(statement => statement.Id);

        builder.Property(statement => statement.Id)
            .UseIdentityByDefaultColumn();

        builder.Property(statement => statement.StatementMonth)
            .IsRequired();

        builder.Property(statement => statement.CompanyName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(statement => statement.TotalAmount)
            .IsRequired();

        builder.Property(statement => statement.UploadedAtUtc)
            .IsRequired();

        builder.HasIndex(statement => new { statement.PetrolCardId, statement.StatementMonth })
            .IsUnique();

        builder.HasIndex(statement => statement.DocumentId);

        builder.HasOne(statement => statement.Vehicle)
            .WithOne(vehicle => vehicle.Statement)
            .HasForeignKey<StandardBankPetrolCardVehicle>(vehicle => vehicle.StatementId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(statement => statement.Usage)
            .WithOne(usage => usage.Statement)
            .HasForeignKey<StandardBankPetrolCardUsage>(usage => usage.StatementId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(statement => statement.Transactions)
            .WithOne(transaction => transaction.Statement)
            .HasForeignKey(transaction => transaction.StatementId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
