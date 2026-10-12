using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Configurations;

/// <summary>
/// Configures Standard Bank petrol-card vehicle persistence.
/// </summary>
public sealed class StandardBankPetrolCardVehicleConfiguration : IEntityTypeConfiguration<StandardBankPetrolCardVehicle>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StandardBankPetrolCardVehicle> builder)
    {
        builder.ToTable("Vehicles");

        builder.HasKey(vehicle => vehicle.Id);

        builder.Property(vehicle => vehicle.Id)
            .UseIdentityByDefaultColumn();

        builder.Property(vehicle => vehicle.VehicleDescription)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(vehicle => vehicle.RegistrationNumber)
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(vehicle => vehicle.OpeningOdometer)
            .IsRequired();

        builder.Property(vehicle => vehicle.ClosingOdometer)
            .IsRequired();

        builder.Property(vehicle => vehicle.DistanceTravelledKilometres)
            .IsRequired();

        builder.Property(vehicle => vehicle.TankCapacityLitres)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(vehicle => vehicle.FuelType)
            .IsRequired()
            .HasMaxLength(40);

        builder.HasIndex(vehicle => vehicle.StatementId)
            .IsUnique();
    }
}
