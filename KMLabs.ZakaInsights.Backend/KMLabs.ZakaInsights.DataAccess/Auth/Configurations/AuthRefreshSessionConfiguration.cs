using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Auth.Configurations
{
    /// <summary>Configures refresh-session ownership and atomic rotation.</summary>
    public sealed class AuthRefreshSessionConfiguration : IEntityTypeConfiguration<AuthRefreshSession>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<AuthRefreshSession> builder)
        {
            builder.ToTable("RefreshSessions");

            builder.HasKey(session => session.Id);

            builder.Property(session => session.TokenHash)
                .HasMaxLength(64)
                .IsRequired()
                .IsConcurrencyToken();

            builder.Property(session => session.UserId)
                .HasMaxLength(64)
                .IsRequired();

            builder.HasIndex(session => session.TokenHash)
                .IsUnique();

            builder.HasIndex(session => session.ExpiresAt);

            builder.HasOne(session => session.User)
                .WithMany()
                .HasForeignKey(session => session.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
