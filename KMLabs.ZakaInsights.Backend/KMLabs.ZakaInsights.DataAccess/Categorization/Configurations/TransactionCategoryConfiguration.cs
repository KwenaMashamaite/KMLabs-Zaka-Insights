using KMLabs.ZakaInsights.DataAccess.Categorization.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Configurations
{
    public sealed class TransactionCategoryConfiguration : IEntityTypeConfiguration<TransactionCategory>
    {
        public void Configure(EntityTypeBuilder<TransactionCategory> builder)
        {
            builder.ToTable("TransactionCategories");

            builder.HasKey(category => category.Id);

            builder.Property(category => category.UserId)
                .IsRequired()
                .HasMaxLength(128);

            builder.Property(category => category.Name)
                .IsRequired()
                .HasMaxLength(120);

            builder.Property(category => category.Icon)
                .IsRequired()
                .HasMaxLength(40);

            builder.HasIndex(category => new { category.UserId, category.Name })
                .IsUnique();

            builder.HasOne(category => category.ParentCategory)
                .WithMany(category => category.Subcategories)
                .HasForeignKey(category => category.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(category => category.Rules)
                .WithOne(rule => rule.TransactionCategory)
                .HasForeignKey(rule => rule.TransactionCategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
