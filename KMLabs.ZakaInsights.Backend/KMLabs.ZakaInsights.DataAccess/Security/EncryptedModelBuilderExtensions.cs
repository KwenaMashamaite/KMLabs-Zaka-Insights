using System.Globalization;
using System.Reflection;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace KMLabs.ZakaInsights.DataAccess.Security;

/// <summary>
/// Applies encrypted storage conversions to marked entity properties.
/// </summary>
public static class EncryptedModelBuilderExtensions
{
    /// <summary>
    /// Configures value conversions and unbounded text storage for properties marked with
    /// <see cref="EncryptedAttribute"/>.
    /// </summary>
    /// <param name="modelBuilder">The model builder containing the entity properties to configure.</param>
    /// <param name="encryptor">The service used by the value conversions during persistence and materialization.</param>
    /// <exception cref="InvalidOperationException">
    /// A marked property uses a type that is not supported by the encrypted value converters.
    /// </exception>
    public static void ApplyDataEncryption(this ModelBuilder modelBuilder, IDataEncryptor encryptor)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                var propertyInfo = property.PropertyInfo;
                if (propertyInfo?.GetCustomAttribute<EncryptedAttribute>() is null)
                {
                    continue;
                }

                var purpose = $"{entityType.ClrType.FullName}.{propertyInfo.Name}";
                if (property.ClrType == typeof(string))
                {
                    property.SetValueConverter(new ValueConverter<string, string>(
                        value => encryptor.Protect(value, purpose)!,
                        value => encryptor.Unprotect(value, purpose)!));
                }
                else if (property.ClrType == typeof(decimal))
                {
                    property.SetValueConverter(new ValueConverter<decimal, string>(
                        value => encryptor.Protect(value.ToString(CultureInfo.InvariantCulture), purpose)!,
                        value => decimal.Parse(encryptor.Unprotect(value, purpose)!, CultureInfo.InvariantCulture)));
                }
                else if (property.ClrType == typeof(decimal?))
                {
                    property.SetValueConverter(new ValueConverter<decimal?, string?>(
                        value => value.HasValue
                            ? encryptor.Protect(value.Value.ToString(CultureInfo.InvariantCulture), purpose)
                            : null,
                        value => value == null
                            ? null
                            : decimal.Parse(encryptor.Unprotect(value, purpose)!, CultureInfo.InvariantCulture)));
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Encrypted property '{purpose}' has unsupported type '{property.ClrType.Name}'.");
                }

                property.SetColumnType("text");
                property.SetMaxLength(null);
            }
        }
    }
}
