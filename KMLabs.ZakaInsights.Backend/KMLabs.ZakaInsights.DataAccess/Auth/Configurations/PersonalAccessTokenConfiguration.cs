using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Auth.Configurations;

/// <summary>
/// Configures persisted personal access tokens.
/// </summary>
public sealed class PersonalAccessTokenConfiguration : IEntityTypeConfiguration<PersonalAccessToken>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PersonalAccessToken> builder)
    {
        builder.ToTable("PersonalAccessTokens");

        builder.HasKey(token => token.Id);

        builder.Property(token => token.Id)
            .UseIdentityByDefaultColumn();

        builder.Property(token => token.UserId)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(token => token.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(token => token.TokenHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(token => token.TokenPrefix)
            .IsRequired()
            .HasMaxLength(24);

        builder.HasIndex(token => token.TokenHash)
            .IsUnique();

        builder.HasIndex(token => new
        {
            token.UserId,
            token.Name
        });

        builder.HasOne(token => token.User)
            .WithMany(user => user.PersonalAccessTokens)
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
