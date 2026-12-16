using KMLabs.ZakaInsights.DataAccess.Chat.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Chat.Configurations
{
    /// <summary>Configures persisted AI assistant operation-level permissions.</summary>
    public sealed class AgentToolOperationPermissionConfiguration
        : IEntityTypeConfiguration<AgentToolOperationPermission>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<AgentToolOperationPermission> builder)
        {
            builder.ToTable("AgentToolOperationPermissions");
            builder.HasKey(permission => permission.Id);
            builder.Property(permission => permission.Id).UseIdentityByDefaultColumn();
            builder.Property(permission => permission.OwnerUserId).IsRequired().HasMaxLength(120);
            builder.Property(permission => permission.CapabilityKey).IsRequired().HasMaxLength(64);
            builder.Property(permission => permission.SubAreaKey).IsRequired().HasMaxLength(64);
            builder.Property(permission => permission.OperationKey).IsRequired().HasMaxLength(96);
            builder.HasIndex(permission => new
            {
                permission.OwnerUserId,
                permission.CapabilityKey,
                permission.SubAreaKey,
                permission.OperationKey
            }).IsUnique();
        }
    }
}
