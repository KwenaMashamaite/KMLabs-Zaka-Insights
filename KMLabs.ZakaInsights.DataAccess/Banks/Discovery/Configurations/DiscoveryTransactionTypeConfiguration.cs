using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Configurations
{
    public class DiscoveryTransactionTypeConfiguration : IEntityTypeConfiguration<DiscoveryTransactionType>
    {
        public void Configure(EntityTypeBuilder<DiscoveryTransactionType> builder)
        {
            builder.ToTable("TransactionTypes");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.Name).IsRequired();
        }
    }
}
