using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Auth.Configurations
{
    /// <summary>Configures spent refresh-token digests and their owning sign-in.</summary>
    public sealed class AuthUsedRefreshTokenConfiguration : IEntityTypeConfiguration<AuthUsedRefreshToken>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<AuthUsedRefreshToken> builder)
        {
            builder.ToTable("UsedRefreshTokens");

            builder.HasKey(token => token.TokenHash);

            builder.Property(token => token.TokenHash)
                .HasMaxLength(64);

            builder.HasOne<AuthRefreshSession>()
                .WithMany()
                .HasForeignKey(token => token.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
