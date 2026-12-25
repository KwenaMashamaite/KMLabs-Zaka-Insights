using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Configurations;

/// <summary>Configures the vehicle finance statement.</summary>
public sealed class CarFinanceStatementConfiguration : IEntityTypeConfiguration<CarFinanceStatement>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CarFinanceStatement> builder)
    {
        builder.ToTable("Statements");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id)
            .UseIdentityByDefaultColumn();
        builder.Property(item => item.InvoiceNumber)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(item => item.VehicleDescription)
            .IsRequired();
        builder.Property(item => item.Frequency)
            .HasMaxLength(32)
            .IsRequired();
        builder.HasOne(item => item.Account)
            .WithMany(account => account.Statements)
            .HasForeignKey(item => item.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.AccountId, item.InvoiceNumber })
            .IsUnique();
        builder.HasIndex(item => new { item.AccountId, item.PeriodStart, item.PeriodEnd })
            .IsUnique();
        builder.HasIndex(item => item.DocumentId);
        builder.Property(item => item.OriginalCapital)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.OutstandingCapital)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.ActualContractBalance)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.InstalmentAmount)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.BalloonResidual)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.AdvanceAmount)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.ArrearAmount)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.InstalmentDueAmount)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.AmountDue)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.PaymentsReceived)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.Interest)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.Fees)
            .HasPrecision(18, 2)
            .IsRequired();
        builder.Property(item => item.OpeningBalance)
            .HasPrecision(18, 2)
            .IsRequired();
    }
}
