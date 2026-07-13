using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Auth.Configurations
{
    public sealed class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
    {
        public void Configure(EntityTypeBuilder<UserSettings> builder)
        {
            builder.ToTable("UserSettings");

            builder.HasKey(settings => settings.UserId);

            builder.Property(settings => settings.UserId)
                .HasMaxLength(64);

            builder.Property(settings => settings.InternalTransferMatchingEnabled)
                .HasDefaultValue(true);

            builder.Property(settings => settings.CrossBankTransferMatchingEnabled)
                .HasDefaultValue(true);

            builder.Property(settings => settings.ProtectedDocumentPassword)
                .HasMaxLength(2000);

            builder.Property(settings => settings.DocumentPasswordResetCodeHash)
                .HasMaxLength(128);

            builder.Property(settings => settings.BudgetDocumentDeliveryDayOfMonth);

            builder.Property(settings => settings.BudgetDocumentDeliveryTime);

            builder.Property(settings => settings.BudgetDocumentDeliveryReportSelection)
                .HasDefaultValue(0);

            builder.Property(settings => settings.LastBudgetDocumentDeliveredPeriodEnd);

            builder.HasOne(settings => settings.User)
                .WithOne(user => user.Settings)
                .HasForeignKey<UserSettings>(settings => settings.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
