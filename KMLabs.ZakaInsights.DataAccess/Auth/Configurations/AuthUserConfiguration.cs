using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Auth.Configurations
{
    public class AuthUserConfiguration : IEntityTypeConfiguration<AuthUser>
    {
        public void Configure(EntityTypeBuilder<AuthUser> builder)
        {
            builder.ToTable("Users");

            builder.HasKey(user => user.Id);

            builder.Property(user => user.Id)
                .HasMaxLength(64);

            builder.Property(user => user.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(user => user.Surname)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(user => user.Email)
                .IsRequired()
                .HasMaxLength(256);

            builder.Property(user => user.NormalizedEmail)
                .IsRequired()
                .HasMaxLength(256);

            builder.Property(user => user.PasswordHash)
                .HasMaxLength(1000);

            builder.Property(user => user.EmailVerificationCodeHash)
                .HasMaxLength(128);

            builder.Property(user => user.SignInOtpCodeHash)
                .HasMaxLength(128);

            builder.Property(user => user.SignInOtpChallengeHash)
                .HasMaxLength(128);

            builder.Property(user => user.PasswordResetCodeHash)
                .HasMaxLength(128);

            builder.Property(user => user.GoogleSubject)
                .HasMaxLength(256);

            builder.HasIndex(user => user.NormalizedEmail)
                .IsUnique();

            builder.HasIndex(user => user.GoogleSubject)
                .IsUnique();
        }
    }
}
