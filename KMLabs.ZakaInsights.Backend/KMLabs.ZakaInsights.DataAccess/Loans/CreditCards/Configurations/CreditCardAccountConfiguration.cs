using KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Configurations
{
    /// <summary>
    /// Configures persistence for computed credit-card positions.
    /// </summary>
    public sealed class CreditCardAccountConfiguration : IEntityTypeConfiguration<CreditCardAccount>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<CreditCardAccount> builder)
        {
            builder.ToTable("Accounts");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id)
                .UseIdentityByDefaultColumn();

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(x => x.Provider)
                .IsRequired()
                .HasMaxLength(32);

            builder.Property(x => x.AccountNumber)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(x => x.AccountName)
                .IsRequired()
                .HasMaxLength(120);

            builder.Property(x => x.CreditLimit)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.AmountOwed)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.AvailableCredit)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.UtilizationPercent)
                .HasPrecision(7, 4)
                .IsRequired();

            builder.Property(x => x.DataThrough)
                .IsRequired();

            builder.Property(x => x.UpdatedAtUtc)
                .IsRequired();

            builder.HasIndex(x => new { x.UserId, x.Provider, x.AccountNumber })
                .IsUnique();
        }
    }
}
