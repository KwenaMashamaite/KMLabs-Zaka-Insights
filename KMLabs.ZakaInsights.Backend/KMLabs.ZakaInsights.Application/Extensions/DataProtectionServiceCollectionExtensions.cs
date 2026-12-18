using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KMLabs.ZakaInsights.DataAccess.DataProtection.Context;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KMLabs.ZakaInsights.Application.Extensions;

/// <summary>
/// Registers the deployment's Data Protection key store independently of document retention.
/// </summary>
internal static class DataProtectionServiceCollectionExtensions
{
    private const string ApplicationName = "KMLabs.ZakaInsights";
    private const string SectionName = "DataProtection";

    /// <summary>
    /// Preserves the existing filesystem store by default and requires certificate protection in database mode.
    /// </summary>
    /// <param name="services">The application service registrations.</param>
    /// <param name="configuration">The server configuration.</param>
    public static void AddApplicationDataProtection(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(SectionName);
        var keyStore = settings["KeyStore"]?.Trim() ?? "FileSystem";
        var builder = services.AddDataProtection().SetApplicationName(ApplicationName);

        if (string.Equals(keyStore, "FileSystem", StringComparison.OrdinalIgnoreCase))
        {
            var keyPath = Path.GetFullPath(settings["KeyPath"] ?? "data-protection-keys");
            builder.PersistKeysToFileSystem(new DirectoryInfo(keyPath));
            return;
        }

        if (!string.Equals(keyStore, "Database", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("DataProtection:KeyStore must be FileSystem or Database.");
        }

        var certificate = LoadDatabaseKeyEncryptionCertificate(settings);
        builder
            .PersistKeysToDbContext<DataProtectionKeysDbContext>()
            .ProtectKeysWithCertificate(certificate);
    }

    private static X509Certificate2 LoadDatabaseKeyEncryptionCertificate(IConfiguration settings)
    {
        var certificateValue = settings["KeyEncryptionCertificateBase64"];
        var certificatePassword = settings["KeyEncryptionCertificatePassword"];
        if (string.IsNullOrWhiteSpace(certificateValue) || string.IsNullOrWhiteSpace(certificatePassword))
        {
            throw new InvalidOperationException(
                "Database Data Protection requires a Base64 .pfx and password in " +
                "DataProtection:KeyEncryptionCertificateBase64 and DataProtection:KeyEncryptionCertificatePassword.");
        }

        byte[]? pfx = null;
        X509Certificate2? certificate = null;
        try
        {
            pfx = Convert.FromBase64String(certificateValue);
            certificate = X509CertificateLoader.LoadPkcs12(
                pfx,
                certificatePassword,
                X509KeyStorageFlags.EphemeralKeySet);

            using var privateKey = certificate.GetRSAPrivateKey();
            if (privateKey is null || privateKey.KeySize < 2048)
            {
                throw new InvalidOperationException(
                    "The Data Protection certificate must include an RSA private key of at least 2048 bits.");
            }

            var result = certificate;
            certificate = null;
            return result;
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("DataProtection:KeyEncryptionCertificateBase64 must be valid Base64.");
        }
        catch (CryptographicException)
        {
            throw new InvalidOperationException("The Data Protection .pfx could not be opened. Check the certificate and password.");
        }
        finally
        {
            certificate?.Dispose();
            if (pfx is not null)
            {
                CryptographicOperations.ZeroMemory(pfx);
            }
        }
    }
}
