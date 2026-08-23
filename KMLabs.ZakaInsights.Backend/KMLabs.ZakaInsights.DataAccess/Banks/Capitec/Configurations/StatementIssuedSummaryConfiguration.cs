using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Configurations
{
    public class StatementIssuedSummaryConfiguration : IEntityTypeConfiguration<StatementIssuedSummary>
    {
        public void Configure(EntityTypeBuilder<StatementIssuedSummary> builder)
        {
            builder.ToTable("StatementIssuedSummaries");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.Total).HasPrecision(18, 2);

            builder.HasOne(x => x.SummaryGroup)
                .WithMany(x => x.Summaries)
                .HasForeignKey(x => x.SummaryGroupId);
        }
    }
}
