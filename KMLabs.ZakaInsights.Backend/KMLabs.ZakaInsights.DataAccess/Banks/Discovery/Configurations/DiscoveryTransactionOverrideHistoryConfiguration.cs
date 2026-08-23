using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Configurations
{
    /// <summary>Configures persisted Discovery transaction override history.</summary>
    public sealed class DiscoveryTransactionOverrideHistoryConfiguration : IEntityTypeConfiguration<DiscoveryTransactionOverrideHistory>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<DiscoveryTransactionOverrideHistory> builder)
        {
            builder.ToTable("TransactionOverrideHistory", table => table.HasCheckConstraint(
                "CK_TransactionOverrideHistory_Field",
                "\"Field\" IN ('Description', 'Category')"));
            builder.HasKey(history => history.Id);
            builder.Property(history => history.Id).UseIdentityByDefaultColumn();
            builder.Property(history => history.Field).HasMaxLength(32).IsRequired();
            builder.Property(history => history.PreviousValue).HasMaxLength(500);
            builder.Property(history => history.NewValue).HasMaxLength(500);
            builder.Property(history => history.ChangedAtUtc).IsRequired();
            builder.HasIndex(history => new { history.TransactionId, history.ChangedAtUtc });
            builder.HasOne(history => history.Transaction)
                .WithMany(transaction => transaction.OverrideHistory)
                .HasForeignKey(history => history.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
