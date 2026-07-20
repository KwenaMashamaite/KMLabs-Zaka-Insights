using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Configurations
{
    /// <summary>Configures persisted Capitec transaction override history.</summary>
    public sealed class TransactionOverrideHistoryConfiguration : IEntityTypeConfiguration<TransactionOverrideHistory>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<TransactionOverrideHistory> builder)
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
