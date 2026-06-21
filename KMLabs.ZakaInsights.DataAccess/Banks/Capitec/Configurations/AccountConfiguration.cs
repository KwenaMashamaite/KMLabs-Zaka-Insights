using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Configurations
{
    public class AccountConfiguration : IEntityTypeConfiguration<Account>
    {
        public void Configure(EntityTypeBuilder<Account> builder)
        {
            builder.ToTable("Accounts");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.AccountNumber)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(120);

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(x => x.IsSavingsAccount)
                .IsRequired();

            builder.Property(x => x.SavingsName)
                .HasMaxLength(120);

            builder.Property(x => x.UtilizationTargetPercent)
                .HasPrecision(5, 2);

            builder.HasIndex(x => new { x.UserId, x.AccountNumber })
                .IsUnique();

            builder.HasOne(x => x.AccountType)
                .WithMany(x => x.Accounts)
                .HasForeignKey(x => x.AccountTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
