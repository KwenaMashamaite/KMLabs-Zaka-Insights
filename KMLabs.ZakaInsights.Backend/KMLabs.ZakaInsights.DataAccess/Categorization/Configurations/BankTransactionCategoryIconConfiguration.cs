using KMLabs.ZakaInsights.DataAccess.Categorization.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Configurations
{
    /// <summary>
    /// Configures persistence for the user's bank category icon selections.
    /// </summary>
    public sealed class BankTransactionCategoryIconConfiguration : IEntityTypeConfiguration<BankTransactionCategoryIcon>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<BankTransactionCategoryIcon> builder)
        {
            builder.ToTable("BankTransactionCategoryIcons");

            builder.HasKey(selection => new { selection.UserId, selection.CategoryKey });

            builder.Property(selection => selection.UserId)
                .HasMaxLength(128);

            builder.Property(selection => selection.Icon)
                .IsRequired()
                .HasMaxLength(64);
        }
    }
}
