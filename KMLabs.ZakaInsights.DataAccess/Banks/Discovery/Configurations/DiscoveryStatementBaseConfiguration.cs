using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Configurations
{
    public class DiscoveryStatementBaseConfiguration : IEntityTypeConfiguration<DiscoveryStatementBase>
    {
        public void Configure(EntityTypeBuilder<DiscoveryStatementBase> builder)
        {
            builder.ToTable("Statements");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.Name).IsRequired();
            builder.Property(x => x.CreatedAtUtc)
                .HasDefaultValueSql("now()")
                .ValueGeneratedOnAdd();

            builder.HasOne(x => x.Account)
                   .WithMany(x => x.Statements)
                   .HasForeignKey(x => x.AccountId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.Transactions)
                   .WithOne(t => t.Statement)
                   .HasForeignKey(t => t.StatementId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
