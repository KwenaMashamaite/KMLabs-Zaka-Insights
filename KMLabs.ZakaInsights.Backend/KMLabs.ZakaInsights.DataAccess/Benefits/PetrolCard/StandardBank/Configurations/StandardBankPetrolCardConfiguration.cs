using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Configurations;

/// <summary>
/// Configures Standard Bank petrol-card persistence.
/// </summary>
public sealed class StandardBankPetrolCardConfiguration : IEntityTypeConfiguration<StandardBankPetrolCard>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StandardBankPetrolCard> builder)
    {
        builder.ToTable("PetrolCards");

        builder.HasKey(petrolCard => petrolCard.Id);

        builder.Property(petrolCard => petrolCard.Id)
            .UseIdentityByDefaultColumn();

        builder.Property(petrolCard => petrolCard.UserId)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(petrolCard => petrolCard.CompanyLimit)
            .IsRequired();

        builder.Property(petrolCard => petrolCard.CreatedAtUtc)
            .IsRequired();

        builder.Property(petrolCard => petrolCard.UpdatedAtUtc)
            .IsRequired();

        builder.HasIndex(petrolCard => petrolCard.UserId)
            .IsUnique();

        builder.HasMany(petrolCard => petrolCard.Statements)
            .WithOne(statement => statement.PetrolCard)
            .HasForeignKey(statement => statement.PetrolCardId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
