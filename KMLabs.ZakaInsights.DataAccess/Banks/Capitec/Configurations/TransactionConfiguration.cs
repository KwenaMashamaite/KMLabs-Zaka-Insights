using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Configurations
{
    public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
    {
        public void Configure(EntityTypeBuilder<Transaction> builder)
        {
            builder.ToTable("Transactions", table => table.HasCheckConstraint(
                "CK_Transactions_ParentTransactionId_NotSelf",
                "\"ParentTransactionId\" IS NULL OR \"ParentTransactionId\" <> \"Id\""));

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.Description)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(x => x.DescriptionOverride)
                .HasMaxLength(500);

            builder.Property(x => x.NameOverride)
                .HasMaxLength(200);

            builder.Property(x => x.CategoryOverride)
                .HasMaxLength(200);

            builder.Property(x => x.MoneyIn).HasPrecision(18, 2);
            builder.Property(x => x.MoneyOut).HasPrecision(18, 2);
            builder.Property(x => x.Fee).HasPrecision(18, 2);
            builder.Property(x => x.Balance).HasPrecision(18, 2);

            builder.HasIndex(x => x.ParentTransactionId);

            builder.HasOne(x => x.ParentTransaction)
                .WithMany(x => x.SplitTransactions)
                .HasForeignKey(x => x.ParentTransactionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Classification)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => x.ClassificationId);
        }
    }
}
