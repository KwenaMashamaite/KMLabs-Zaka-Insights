using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Configurations
{
    public class DiscoveryTransactionConfiguration : IEntityTypeConfiguration<DiscoveryTransaction>
    {
        public void Configure(EntityTypeBuilder<DiscoveryTransaction> builder)
        {
            builder.ToTable("Transactions", table => table.HasCheckConstraint(
                "CK_Transactions_ParentTransactionId_NotSelf",
                "\"ParentTransactionId\" IS NULL OR \"ParentTransactionId\" <> \"Id\""));

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.Amount).IsRequired();
            builder.Property(x => x.IsCredit).IsRequired();
            builder.Property(x => x.Type).IsRequired();
            builder.Property(x => x.TypeOverride).HasMaxLength(200);
            builder.Property(x => x.Details).IsRequired();
            builder.Property(x => x.DetailsOverride);
            builder.Property(x => x.NameOverride).HasMaxLength(200);
            builder.Property(x => x.ImportSource)
                .IsRequired()
                .HasConversion<string>()
                .HasMaxLength(32)
                .HasDefaultValue(DiscoveryTransactionImportSource.statementFile);

            builder.HasIndex(x => x.ParentTransactionId);

            builder.HasOne(x => x.ParentTransaction)
                .WithMany(x => x.SplitTransactions)
                .HasForeignKey(x => x.ParentTransactionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.TransactionType)
                   .WithMany(t => t.Transactions)
                   .HasForeignKey(x => x.TransactionTypeId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
