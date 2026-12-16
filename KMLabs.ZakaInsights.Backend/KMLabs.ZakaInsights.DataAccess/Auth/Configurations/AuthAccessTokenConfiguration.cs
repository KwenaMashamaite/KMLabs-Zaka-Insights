using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Auth.Configurations
{
    public class AuthAccessTokenConfiguration : IEntityTypeConfiguration<AuthAccessToken>
    {
        public void Configure(EntityTypeBuilder<AuthAccessToken> builder)
        {
            builder.ToTable("AccessTokens");

            builder.HasKey(token => token.Id);

            builder.Property(token => token.Id)
                .UseIdentityByDefaultColumn();

            builder.Property(token => token.UserId)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(token => token.TokenHash)
                .IsRequired()
                .HasMaxLength(128);

            builder.HasIndex(token => token.TokenHash)
                .IsUnique();

            builder.HasOne<AuthRefreshSession>()
                .WithMany()
                .HasForeignKey(token => token.RefreshSessionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(token => token.User)
                .WithMany(user => user.AccessTokens)
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
