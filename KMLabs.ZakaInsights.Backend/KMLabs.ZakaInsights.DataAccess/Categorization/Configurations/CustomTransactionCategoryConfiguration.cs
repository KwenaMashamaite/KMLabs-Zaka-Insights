using KMLabs.ZakaInsights.DataAccess.Categorization.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Configurations
{
    /// <summary>
    /// Configures persistence for shared user-defined transaction categories.
    /// </summary>
    public sealed class CustomTransactionCategoryConfiguration : IEntityTypeConfiguration<CustomTransactionCategory>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<CustomTransactionCategory> builder)
        {
            builder.ToTable("CustomTransactionCategories");

            builder.HasKey(category => category.Id);

            builder.Property(category => category.UserId)
                .IsRequired()
                .HasMaxLength(128);

            builder.Property(category => category.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(category => category.Icon).HasMaxLength(64);

            builder.Property(category => category.CreatedAtUtc)
                .IsRequired();

            builder.Property(category => category.UpdatedAtUtc)
                .IsRequired();

            builder.HasIndex(category => new { category.UserId, category.Name })
                .IsUnique();
        }
    }
}
