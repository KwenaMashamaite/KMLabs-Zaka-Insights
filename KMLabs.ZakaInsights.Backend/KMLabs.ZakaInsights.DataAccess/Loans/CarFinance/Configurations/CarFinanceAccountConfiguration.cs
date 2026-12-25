using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Configurations;

/// <summary>Configures the vehicle finance account.</summary>
public sealed class CarFinanceAccountConfiguration : IEntityTypeConfiguration<CarFinanceAccount>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CarFinanceAccount> builder)
    {
        builder.ToTable("Accounts");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id)
            .UseIdentityByDefaultColumn();
        builder.Property(item => item.UserId)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(item => item.Provider)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(item => item.AccountNumber)
            .HasMaxLength(64)
            .IsRequired();
        builder.HasIndex(item => new { item.UserId, item.Provider, item.AccountNumber })
            .IsUnique();
    }
}
