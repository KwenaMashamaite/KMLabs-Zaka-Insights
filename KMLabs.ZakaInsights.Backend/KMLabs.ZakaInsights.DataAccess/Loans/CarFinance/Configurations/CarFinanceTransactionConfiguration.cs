using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Configurations;

/// <summary>Configures the vehicle finance transaction.</summary>
public sealed class CarFinanceTransactionConfiguration : IEntityTypeConfiguration<CarFinanceTransaction>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CarFinanceTransaction> builder)
    {
        builder.ToTable("Transactions");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id)
            .UseIdentityByDefaultColumn();
        builder.Property(item => item.Description)
            .IsRequired();
        builder.Property(item => item.Amount)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.Balance)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.HasOne(item => item.Statement)
            .WithMany(statement => statement.Transactions)
            .HasForeignKey(item => item.StatementId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.StatementId, item.Sequence })
            .IsUnique();
    }
}
