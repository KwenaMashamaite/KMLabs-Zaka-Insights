using KMLabs.ZakaInsights.DataAccess.Documents.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Documents.Configurations
{
    /// <summary>
    /// Configures document persistence.
    /// </summary>
    public sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<Document> builder)
        {
            builder.ToTable("Documents");

            builder.HasKey(document => document.Id);

            builder.Property(document => document.UserId)
                .HasMaxLength(450)
                .IsRequired();

            builder.Property(document => document.OriginalFileName)
                .HasMaxLength(255)
                .IsRequired();

            builder.Property(document => document.StoredFileName)
                .HasMaxLength(255)
                .IsRequired();

            builder.Property(document => document.ContentType)
                .HasMaxLength(150)
                .IsRequired();

            builder.Property(document => document.RelativePath)
                .HasMaxLength(1024)
                .IsRequired();

            builder.Property(document => document.StorageKey)
                .HasMaxLength(512);

            builder.Property(document => document.ProtectedPassword)
                .HasMaxLength(2048);

            builder.HasIndex(document => new
            {
                document.UserId,
                document.DocumentType,
                document.CreatedAtUtc
            });

            builder.HasIndex(document => new
                {
                    document.UserId,
                    document.StorageKey
                })
                .IsUnique();
        }
    }
}
