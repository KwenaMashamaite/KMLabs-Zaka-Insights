using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Configurations
{
    public class DiscoverySavingsAccountStatementConfiguration : IEntityTypeConfiguration<DiscoverySavingsAccountStatement>
    {
        public void Configure(EntityTypeBuilder<DiscoverySavingsAccountStatement> builder)
        {
            builder.ToTable("SavingsAccountStatements");
        }
    }
}
