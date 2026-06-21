using KMLabs.ZakaInsights.DataAccess.Categorization.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Configurations
{
    public sealed class TransactionCategoryComponentConfiguration : IEntityTypeConfiguration<TransactionCategoryComponent>
    {
        public void Configure(EntityTypeBuilder<TransactionCategoryComponent> builder)
        {
            builder.ToTable("TransactionCategoryComponents");

            builder.HasKey(component => component.Id);

            builder.Property(component => component.UserId)
                .IsRequired()
                .HasMaxLength(128);

            builder.HasIndex(component => new
                {
                    component.ParentCategoryId,
                    component.ChildCategoryId
                })
                .IsUnique();

            builder.HasOne(component => component.ParentCategory)
                .WithMany(category => category.Components)
                .HasForeignKey(component => component.ParentCategoryId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(component => component.ChildCategory)
                .WithMany(category => category.ParentComponents)
                .HasForeignKey(component => component.ChildCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
