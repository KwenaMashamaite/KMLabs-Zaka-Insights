using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Auth.Configurations;

/// <summary>
/// Configures persistence for the singleton database encryption state.
/// </summary>
public sealed class DataEncryptionStateConfiguration : IEntityTypeConfiguration<DataEncryptionState>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataEncryptionStateConfiguration"/> class.
    /// </summary>
    public DataEncryptionStateConfiguration()
    {
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<DataEncryptionState> builder)
    {
        builder.ToTable("DataEncryptionState");
        builder.HasKey(state => state.Id);
        builder.Property(state => state.Id).ValueGeneratedNever();
        builder.Property(state => state.ActiveKeyId).HasMaxLength(100);
    }
}
