using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Configurations
{
    public class StatementIssuedSummaryItemConfiguration : IEntityTypeConfiguration<StatementIssuedSummaryItem>
    {
        public void Configure(EntityTypeBuilder<StatementIssuedSummaryItem> builder)
        {
            builder.ToTable("StatementIssuedSummaryItems");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.Amount).HasPrecision(18, 2);

            builder.HasOne(x => x.Classification)
                .WithMany(x => x.SummaryItems)
                .HasForeignKey(x => x.ClassificationId);

            builder.HasIndex(x => new { x.StatementIssuedSummaryId, x.ClassificationId })
                .IsUnique();
        }
    }
}
