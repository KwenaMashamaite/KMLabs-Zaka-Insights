using KMLabs.ZakaInsights.DataAccess.Chat.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Chat.Configurations
{
    /// <summary>Configures persisted AI assistant tool permissions.</summary>
    public sealed class AgentToolPermissionConfiguration : IEntityTypeConfiguration<AgentToolPermission>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<AgentToolPermission> builder)
        {
            builder.ToTable("AgentToolPermissions");
            builder.HasKey(permission => permission.Id);
            builder.Property(permission => permission.Id).UseIdentityByDefaultColumn();
            builder.Property(permission => permission.OwnerUserId).IsRequired().HasMaxLength(120);
            builder.Property(permission => permission.CapabilityKey).IsRequired().HasMaxLength(64);
            builder.Property(permission => permission.SubAreaKey).IsRequired().HasMaxLength(64);
            builder.HasIndex(permission => new
            {
                permission.OwnerUserId,
                permission.CapabilityKey,
                permission.SubAreaKey
            }).IsUnique();
        }
    }
}
