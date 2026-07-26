using System.Security.Cryptography;
using KMLabs.ZakaInsights.Application.Services;
using Microsoft.AspNetCore.DataProtection;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class StoredDocumentProtectorTests
{
    [Test]
    public void ProtectAndPrepareForDownload_CsvRoundTripsContent()
    {
        var service = new StoredDocumentProtector();
        var content = "Date,Description,Amount"u8.ToArray();

        var protectedContent = service.Protect(content, "text/csv", "secret");
        var downloadedContent = service.PrepareForDownload(protectedContent, "text/csv", "secret");

        Assert.Multiple(() =>
        {
            Assert.That(protectedContent, Is.Not.EqualTo(content));
            Assert.That(downloadedContent, Is.EqualTo(content));
        });
    }

    [Test]
    public void PrepareForDownload_WithWrongCsvPassword_ThrowsCustomerFacingError()
    {
        var service = new StoredDocumentProtector();
        var protectedContent = service.Protect([1, 2, 3], "text/csv", "correct");

        var exception = Assert.Throws<InvalidOperationException>(
            () => service.PrepareForDownload(protectedContent, "text/csv", "wrong"));

        Assert.Multiple(() =>
        {
            Assert.That(
                exception!.Message,
                Is.EqualTo("The stored document could not be opened with the configured document password."));
            Assert.That(exception.InnerException, Is.TypeOf<AuthenticationTagMismatchException>());
        });
    }

    [Test]
    public void PrepareForDownload_WithUnprotectedCsv_ThrowsCustomerFacingError()
    {
        var service = new StoredDocumentProtector();

        var exception = Assert.Throws<InvalidOperationException>(
            () => service.PrepareForDownload([1, 2, 3], "text/csv", "secret"));

        Assert.That(
            exception!.Message,
            Is.EqualTo(
                "The stored document is not password protected. Reset the document password to secure existing uploads."));
    }

    [Test]
    public void Reprotect_CsvChangesPasswordAndPreservesContent()
    {
        var service = new StoredDocumentProtector();
        byte[] content = [4, 5, 6];
        var initiallyProtected = service.Protect(content, "text/csv", "old-password");

        var reprotected = service.Reprotect(
            initiallyProtected,
            "text/csv",
            "old-password",
            "new-password");

        Assert.Multiple(() =>
        {
            Assert.That(
                service.PrepareForDownload(reprotected, "text/csv", "new-password"),
                Is.EqualTo(content));
            Assert.Throws<InvalidOperationException>(
                () => service.PrepareForDownload(reprotected, "text/csv", "old-password"));
        });
    }

    [Test]
    public void Operations_WithCancelledToken_ThrowBeforeProcessing()
    {
        var service = new StoredDocumentProtector();
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        Assert.Multiple(() =>
        {
            Assert.Throws<OperationCanceledException>(
                () => service.Protect([1], "text/csv", "secret", cancellationSource.Token));
            Assert.Throws<OperationCanceledException>(
                () => service.PrepareForDownload([1], "text/csv", "secret", cancellationSource.Token));
            Assert.Throws<OperationCanceledException>(
                () => service.Reprotect([1], "text/csv", null, "secret", cancellationSource.Token));
        });
    }
}

public sealed class StoredDocumentPasswordProtectorTests
{
    [Test]
    public void ProtectAndUnprotect_RoundTripsPassword()
    {
        var service = new StoredDocumentPasswordProtector(
            new EphemeralDataProtectionProvider());

        var protectedPassword = service.Protect("customer-secret");
        var password = service.Unprotect(protectedPassword);

        Assert.Multiple(() =>
        {
            Assert.That(protectedPassword, Is.Not.EqualTo("customer-secret"));
            Assert.That(password, Is.EqualTo("customer-secret"));
        });
    }

    [Test]
    public void Unprotect_WithDifferentProvider_Throws()
    {
        var firstService = new StoredDocumentPasswordProtector(
            new EphemeralDataProtectionProvider());
        var secondService = new StoredDocumentPasswordProtector(
            new EphemeralDataProtectionProvider());

        var protectedPassword = firstService.Protect("customer-secret");

        Assert.Throws<CryptographicException>(
            () => secondService.Unprotect(protectedPassword));
    }
}
