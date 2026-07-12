using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Configurations
{
    public class StatementConfiguration : IEntityTypeConfiguration<Statement>
    {
        public void Configure(EntityTypeBuilder<Statement> builder)
        {
            builder.ToTable("Statements");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.OpeningBalance).HasPrecision(18, 2);
            builder.Property(x => x.ClosingBalance).HasPrecision(18, 2);
            builder.Property(x => x.AvailableBalance).HasPrecision(18, 2);
            builder.Property(x => x.CreatedAtUtc)
                .HasDefaultValueSql("now()")
                .ValueGeneratedOnAdd();

            builder.HasMany(x => x.Transactions)
                .WithOne(x => x.Statement)
                .HasForeignKey(x => x.StatementId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.IssuedSummaries)
                .WithOne(x => x.Statement)
                .HasForeignKey(x => x.StatementId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
