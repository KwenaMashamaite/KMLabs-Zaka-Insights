using KMLabs.ZakaInsights.DataAccess.Chat.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Chat.Configurations
{
    /// <summary>
    /// Configures the encrypted persistent AI conversation table, ownership lookup index,
    /// field lengths, and UTC activity timestamps.
    /// </summary>
    public sealed class ChatSessionConfiguration : IEntityTypeConfiguration<ChatSession>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<ChatSession> builder)
        {
            builder.ToTable("ChatSessions");

            builder.HasKey(session => session.Id);

            builder.Property(session => session.Id)
                .HasMaxLength(32);

            builder.Property(session => session.UserId)
                .HasMaxLength(64)
                .IsRequired();

            builder.Property(session => session.Title)
                .HasMaxLength(160)
                .IsRequired();

            builder.Property(session => session.AgentHistoryJson)
                .HasColumnType("text")
                .IsRequired();

            builder.Property(session => session.TranscriptJson)
                .HasColumnType("text")
                .IsRequired();

            builder.Property(session => session.ContextCheckpointJson)
                .HasColumnType("text");

            builder.Property(session => session.ContextCheckpointRevision)
                .HasDefaultValue(0L);

            builder.Property(session => session.CreatedAt)
                .IsRequired();

            builder.Property(session => session.UpdatedAt)
                .IsRequired();

            builder.HasIndex(session => new { session.UserId, session.UpdatedAt });
        }
    }
}
