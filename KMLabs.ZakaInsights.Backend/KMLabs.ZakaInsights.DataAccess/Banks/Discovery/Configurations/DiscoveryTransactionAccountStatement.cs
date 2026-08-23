using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Configurations
{
    public class DiscoveryTransactionAccountStatementConfiguration : IEntityTypeConfiguration<DiscoveryTransactionAccountStatement>
    {
        public void Configure(EntityTypeBuilder<DiscoveryTransactionAccountStatement> builder)
        {
            builder.ToTable("TransactionAccountStatements");
        }
    }
}
