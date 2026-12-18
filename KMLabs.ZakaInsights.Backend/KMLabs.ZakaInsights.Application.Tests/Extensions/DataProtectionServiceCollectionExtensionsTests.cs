using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KMLabs.ZakaInsights.Application.Extensions;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.DataProtection.Context;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KMLabs.ZakaInsights.Application.Tests.Extensions;

public sealed class DataProtectionServiceCollectionExtensionsTests
{
    private const string DocumentPassword = "synthetic-document-password";
    private const string CertificatePassword = "synthetic-certificate-password";

    [Test]
    public void FileSystemDefault_UsesExistingKeyRingAndDocumentPasswordPurpose()
    {
        var directory = Directory.CreateTempSubdirectory("zaka-keyring-");
        try
        {
            var legacy = new ServiceCollection();
            legacy
                .AddDataProtection()
                .SetApplicationName("KMLabs.ZakaInsights")
                .PersistKeysToFileSystem(directory);
            string protectedPassword;
            using (var provider = legacy.BuildServiceProvider())
            {
                protectedPassword = PasswordProtector(provider).Protect(DocumentPassword);
            }

            var services = new ServiceCollection();
            services.AddApplicationDataProtection(Configuration(new Dictionary<string, string?>
            {
                ["DataProtection:KeyPath"] = directory.FullName
            }));

            using var replacement = services.BuildServiceProvider();
            Assert.That(PasswordProtector(replacement).Unprotect(protectedPassword), Is.EqualTo(DocumentPassword));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Test]
    public async Task DatabaseMode_EncryptsKeyXmlAndKeepsPasswordsReadableAfterProviderRestart()
    {
        await using var database = new SqliteConnection("Data Source=:memory:");
        await database.OpenAsync();
        await AssertDatabaseRoundTripAsync(options => options.UseSqlite(database), migrate: false);
    }

    [Test]
    public async Task DatabaseMode_UsesMigratedPostgreSqlKeyRingAcrossProviderRestart()
    {
        var raw = Environment.GetEnvironmentVariable("ZAKA_TEST_DATA_PROTECTION_POSTGRES");
        if (string.IsNullOrWhiteSpace(raw))
        {
            Assert.Ignore("Set ZAKA_TEST_DATA_PROTECTION_POSTGRES to a disposable local PostgreSQL database.");
            return;
        }

        var connection = new Npgsql.NpgsqlConnectionStringBuilder(raw);
        if (connection.Host is not ("localhost" or "127.0.0.1" or "::1") ||
            connection.Database?.StartsWith("zaka_keyring_test", StringComparison.Ordinal) != true)
        {
            Assert.Fail("Use a disposable local PostgreSQL database named zaka_keyring_test*.");
        }

        await AssertDatabaseRoundTripAsync(
            options => options.UseNpgsql(raw, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "security")),
            migrate: true);
    }

    [Test]
    public void DatabaseMode_MissingCertificate_FailsRatherThanFallingBack()
    {
        Assert.That(
            () => new ServiceCollection().AddApplicationDataProtection(Configuration(new Dictionary<string, string?>
            {
                ["DataProtection:KeyStore"] = "Database"
            })),
            Throws.InvalidOperationException.With.Message.Contains("DataProtection:KeyEncryptionCertificateBase64"));
    }

    [Test]
    public void DatabaseMode_BadCertificatePassword_DoesNotExposeSecret()
    {
        using var certificate = CreateCertificate();
        var configuration = CertificateConfiguration(certificate);
        const string invalidPassword = "wrong-synthetic-password";
        configuration["DataProtection:KeyEncryptionCertificatePassword"] = invalidPassword;

        var error = Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddApplicationDataProtection(configuration));

        Assert.That(error!.Message, Does.Contain("could not be opened"));
        Assert.That(error.ToString(), Does.Not.Contain(invalidPassword));
    }

    [Test]
    public void DatabaseMode_CertificateWithoutPrivateKey_FailsAtRegistration()
    {
        using var certificate = CreateCertificate();
        using var publicCertificate = X509CertificateLoader.LoadCertificate(certificate.RawData);
        var configuration = CertificateConfiguration(publicCertificate);

        Assert.That(
            () => new ServiceCollection().AddApplicationDataProtection(configuration),
            Throws.InvalidOperationException.With.Message.Contains("RSA private key"));
    }

    [Test]
    public void UnknownStore_FailsAtRegistration()
    {
        Assert.That(
            () => new ServiceCollection().AddApplicationDataProtection(Configuration(new Dictionary<string, string?>
            {
                ["DataProtection:KeyStore"] = "Ephemeral"
            })),
            Throws.InvalidOperationException.With.Message.Contains("FileSystem or Database"));
    }

    private static async Task AssertDatabaseRoundTripAsync(Action<DbContextOptionsBuilder> configure, bool migrate)
    {
        using var certificate = CreateCertificate();
        string protectedPassword;

        using (var first = DatabaseServices(configure, CertificateConfiguration(certificate)))
        {
            using var scope = first.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<DataProtectionKeysDbContext>();
            if (migrate)
            {
                await context.Database.MigrateAsync();
            }
            else
            {
                await context.Database.EnsureCreatedAsync();
            }

            protectedPassword = PasswordProtector(first).Protect(DocumentPassword);
            var keys = await context.DataProtectionKeys.ToListAsync();
            Assert.That(keys, Is.Not.Empty);
            Assert.That(keys.All(key => key.Xml?.Contains("encryptedSecret", StringComparison.Ordinal) == true),
                Is.True, "The persisted key ring must contain only certificate-protected key XML in this test.");
        }

        using var next = DatabaseServices(configure, CertificateConfiguration(certificate));
        Assert.That(PasswordProtector(next).Unprotect(protectedPassword), Is.EqualTo(DocumentPassword));
    }

    private static ServiceProvider DatabaseServices(Action<DbContextOptionsBuilder> configure, IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddDbContext<DataProtectionKeysDbContext>(configure);
        services.AddApplicationDataProtection(configuration);
        return services.BuildServiceProvider();
    }

    private static StoredDocumentPasswordProtector PasswordProtector(IServiceProvider provider)
    {
        return new StoredDocumentPasswordProtector(provider.GetRequiredService<IDataProtectionProvider>());
    }

    private static IConfiguration CertificateConfiguration(X509Certificate2 certificate)
    {
        return Configuration(new Dictionary<string, string?>
        {
            ["DataProtection:KeyStore"] = "Database",
            ["DataProtection:KeyEncryptionCertificateBase64"] =
                Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, CertificatePassword)),
            ["DataProtection:KeyEncryptionCertificatePassword"] = CertificatePassword
        });
    }

    private static IConfiguration Configuration(IReadOnlyDictionary<string, string?> values)
    {
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static X509Certificate2 CreateCertificate()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=ZakaInsights data-protection test",
            key,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(1));
    }
}
