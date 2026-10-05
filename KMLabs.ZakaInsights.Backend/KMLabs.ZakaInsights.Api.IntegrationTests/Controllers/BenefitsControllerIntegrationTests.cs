using System.Net;
using System.Net.Http.Headers;
using System.Text;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Exceptions;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

[TestFixture]
[NonParallelizable]
internal sealed class BenefitsControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    private RecordingDocumentRetentionService Retention =>
        Factory.GetTestService<RecordingDocumentRetentionService>();

    [Test]
    public async Task Import_WithoutAccessToken_ReturnsUnauthorized()
    {
        using var request = MultipartRequest([1], authorized: false);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(Retention.Imports, Is.Empty);
    }

    [Test]
    public async Task Import_WithValidRequest_ForwardsSelectionMetadataAndExactBytes()
    {
        var bytes = Encoding.UTF8.GetBytes("petrol-card-pdf");
        using var request = MultipartRequest(bytes, authorized: true);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var imported = Retention.Imports.Single();
        Assert.Multiple(() =>
        {
            Assert.That(imported.Operation, Is.EqualTo("benefit:PetrolCard:StandardBank"));
            Assert.That(imported.FileName, Is.EqualTo("september.pdf"));
            Assert.That(imported.ContentType, Is.EqualTo("application/pdf"));
            Assert.That(imported.Content, Is.EqualTo(bytes));
        });
    }

    [Test]
    public async Task Import_WithWrongExtension_ReturnsValidationErrorBeforeImport()
    {
        using var multipart = new MultipartFormDataContent();
        var file = new ByteArrayContent([1]);
        file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        multipart.Add(file, "file", "september.csv");
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/benefits/PetrolCard/import/StandardBank")
        {
            Content = multipart
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(Retention.Imports, Is.Empty);
    }

    [Test]
    public async Task Import_WhenStatementIsNotRecognised_ReturnsProviderValidationMessage()
    {
        Retention.Fail(
            "september.pdf",
            new BenefitImportValidationException("The document is not a recognised Standard Bank petrol-card statement."));
        using var request = MultipartRequest([1], authorized: true);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            await response.Content.ReadAsStringAsync(),
            Does.Contain("The document is not a recognised Standard Bank petrol-card statement."));
    }

    private HttpRequestMessage MultipartRequest(byte[] bytes, bool authorized)
    {
        var multipart = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        multipart.Add(file, "file", "september.pdf");
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/benefits/PetrolCard/import/StandardBank")
        {
            Content = multipart
        };

        if (authorized)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        }

        return request;
    }
}
