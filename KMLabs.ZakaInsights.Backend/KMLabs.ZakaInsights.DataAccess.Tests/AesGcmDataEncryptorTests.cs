using System.Security.Cryptography;
using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Tests;

public sealed class AesGcmDataEncryptorTests
{
    private const string Purpose = "test.entity.property";

    [Test]
    public void Protect_WhenEnabled_ProducesAuthenticatedRandomizedCiphertext()
    {
        var encryptor = CreateEncryptor(enabled: true);

        var first = encryptor.Protect("sensitive value", Purpose);
        var second = encryptor.Protect("sensitive value", Purpose);

        Assert.Multiple(() =>
        {
            Assert.That(first, Does.StartWith("zakaenc:v1:current:"));
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(encryptor.Unprotect(first, Purpose), Is.EqualTo("sensitive value"));
            Assert.That(encryptor.Unprotect(second, Purpose), Is.EqualTo("sensitive value"));
        });
    }

    [Test]
    public void Unprotect_WithDifferentPurpose_RejectsCiphertextSubstitution()
    {
        var encryptor = CreateEncryptor(enabled: true);
        var ciphertext = encryptor.Protect("sensitive value", Purpose);

        Assert.That(
            () => encryptor.Unprotect(ciphertext, "another.property"),
            Throws.TypeOf<AuthenticationTagMismatchException>());
    }

    [Test]
    public void DisabledMode_WritesPlaintextAndCanReadExistingCiphertext()
    {
        var enabled = CreateEncryptor(enabled: true);
        var ciphertext = enabled.Protect("sensitive value", Purpose);
        var disabled = CreateEncryptor(enabled: false);

        Assert.Multiple(() =>
        {
            Assert.That(disabled.Protect("new value", Purpose), Is.EqualTo("new value"));
            Assert.That(disabled.Unprotect(ciphertext, Purpose), Is.EqualTo("sensitive value"));
        });
    }

    [Test]
    public void Lookup_IsStableAndDoesNotContainTheSourceValue()
    {
        var encryptor = CreateEncryptor(enabled: true);

        var first = encryptor.CreateLookup("PERSON@EXAMPLE.COM", Purpose);
        var second = encryptor.CreateLookup("PERSON@EXAMPLE.COM", Purpose);

        Assert.Multiple(() =>
        {
            Assert.That(second, Is.EqualTo(first));
            Assert.That(first, Does.StartWith("zakalookup:v1:current:"));
            Assert.That(first, Does.Not.Contain("PERSON@EXAMPLE.COM"));
        });
    }

    [Test]
    public void Constructor_RejectsMissingOrInvalidActiveKey()
    {
        var options = new DataEncryptionOptions
        {
            Enabled = true,
            ActiveKeyId = "missing",
            Keys = new Dictionary<string, string>()
        };

        Assert.That(() => new AesGcmDataEncryptor(options), Throws.TypeOf<InvalidOperationException>());
    }

    private static AesGcmDataEncryptor CreateEncryptor(bool enabled)
    {
        return new AesGcmDataEncryptor(new DataEncryptionOptions
        {
            Enabled = enabled,
            ActiveKeyId = "current",
            Keys = new Dictionary<string, string>
            {
                ["current"] = Convert.ToBase64String(Enumerable.Range(1, 32).Select(value => (byte)value).ToArray())
            }
        });
    }
}
