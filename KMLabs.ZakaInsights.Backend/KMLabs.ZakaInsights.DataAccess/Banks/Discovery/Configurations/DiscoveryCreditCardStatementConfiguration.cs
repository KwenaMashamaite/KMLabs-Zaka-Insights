using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Configurations
{
    public class DiscoveryCreditCardStatementConfiguration : IEntityTypeConfiguration<DiscoveryCreditCardStatement>
    {
        public void Configure(EntityTypeBuilder<DiscoveryCreditCardStatement> builder)
        {
            builder.ToTable("CreditCardStatements");
        }
    }
}
