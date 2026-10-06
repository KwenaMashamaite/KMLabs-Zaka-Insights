using System.Net;
using System.Net.Http.Headers;
using System.Text;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Exceptions;
using KMLabs.ZakaInsights.DTOs.Benefits;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

[TestFixture]
[NonParallelizable]
internal sealed class BenefitsControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    private RecordingDocumentRetentionService Retention =>
        Factory.GetTestService<RecordingDocumentRetentionService>();

    [TestCase("GET", "/api/benefits/petrol-card")]
    [TestCase("PUT", "/api/benefits/petrol-card/Standard%20Bank/17/limit")]
    public async Task DataEndpoint_WithoutAccessToken_ReturnsUnauthorized(string method, string path)
    {
        var response = await Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task GetPetrolCards_ReturnsCompleteNestedProviderData()
    {
        Factory.BenefitsService
            .GetPetrolCardsAsync(Arg.Any<CancellationToken>())
            .Returns([CreatePetrolCard()]);
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/benefits/petrol-card");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var card = (await ReadAsync<IReadOnlyList<PetrolCardBenefit>>(response)).Data!.Single();
        var statement = card.Statements.Single();
        var transaction = statement.Transactions.Single();
        Assert.Multiple(() =>
        {
            Assert.That(card.Id, Is.EqualTo(17));
            Assert.That(card.Provider, Is.EqualTo("Standard Bank"));
            Assert.That(card.CompanyLimit, Is.EqualTo(1_000m));
            Assert.That(statement.Id, Is.EqualTo(41));
            Assert.That(statement.StatementMonth, Is.EqualTo(new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(statement.CompanyName, Is.EqualTo("ENTELECT SOFTWARE PTY LTD"));
            Assert.That(statement.TotalAmount, Is.EqualTo(1_251.98m));
            Assert.That(statement.DocumentId, Is.EqualTo(73));
            Assert.That(statement.Vehicle.RegistrationNumber, Is.EqualTo("NF45SLGP"));
            Assert.That(statement.Vehicle.OpeningOdometer, Is.EqualTo(8));
            Assert.That(statement.Vehicle.ClosingOdometer, Is.EqualTo(1_022));
            Assert.That(statement.Usage.LitresFuelled, Is.EqualTo(45m));
            Assert.That(statement.Usage.KilometresCovered, Is.EqualTo(1_014));
            Assert.That(transaction.Description, Is.EqualTo("FUEL"));
            Assert.That(transaction.TotalAmount, Is.EqualTo(200m));
            Assert.That(transaction.Litres, Is.EqualTo(7.40m));
        });
    }

    [Test]
    public async Task UpdatePetrolCardLimit_ForwardsEveryRequestField()
    {
        Factory.BenefitsService
            .UpdatePetrolCardLimitAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<decimal>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        using var request = AuthorizedRequest(
            HttpMethod.Put,
            "/api/benefits/petrol-card/Standard%20Bank/17/limit",
            new UpdatePetrolCardLimitRequest(1_500m));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var savedLimit = (await ReadAsync<PetrolCardLimit>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(savedLimit.Provider, Is.EqualTo("Standard Bank"));
            Assert.That(savedLimit.PetrolCardId, Is.EqualTo(17));
            Assert.That(savedLimit.CompanyLimit, Is.EqualTo(1_500m));
        });
        await Factory.BenefitsService.Received(1).UpdatePetrolCardLimitAsync(
            "Standard Bank",
            17,
            1_500m,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task UpdatePetrolCardLimit_WhenLimitIsInvalid_ReturnsBadRequest()
    {
        Factory.BenefitsService
            .UpdatePetrolCardLimitAsync("Standard Bank", 17, -1m, Arg.Any<CancellationToken>())
            .Returns(_ => throw new InvalidOperationException("Company limit cannot be negative."));
        using var request = AuthorizedRequest(
            HttpMethod.Put,
            "/api/benefits/petrol-card/Standard%20Bank/17/limit",
            new UpdatePetrolCardLimitRequest(-1m));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await ReadAsync<object>(response)).Message, Is.EqualTo("Company limit cannot be negative."));
    }

    [Test]
    public async Task UpdatePetrolCardLimit_WhenCardIsNotOwned_ReturnsNotFound()
    {
        Factory.BenefitsService
            .UpdatePetrolCardLimitAsync("Standard Bank", 17, 1_500m, Arg.Any<CancellationToken>())
            .Returns(_ => throw new KeyNotFoundException("The petrol card could not be found."));
        using var request = AuthorizedRequest(
            HttpMethod.Put,
            "/api/benefits/petrol-card/Standard%20Bank/17/limit",
            new UpdatePetrolCardLimitRequest(1_500m));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await ReadAsync<object>(response)).Message, Is.EqualTo("The petrol card could not be found."));
    }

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

    private static PetrolCardBenefit CreatePetrolCard()
    {
        return new PetrolCardBenefit(
            17,
            "Standard Bank",
            1_000m,
            [
                new PetrolCardStatement(
                    41,
                    new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
                    "ENTELECT SOFTWARE PTY LTD",
                    1_251.98m,
                    new DateTime(2026, 10, 5, 8, 0, 0, DateTimeKind.Utc),
                    73,
                    new PetrolCardVehicle("2026 VW POLO 1.0 TSI", "NF45SLGP", 8, 1_022, 1_014, 40m, "Petrol"),
                    new PetrolCardUsage(1_014, 45m, 4.44m, 22.53m),
                    [
                        new PetrolCardTransaction(
                            51,
                            new DateTime(2026, 9, 3, 0, 0, 0, DateTimeKind.Utc),
                            new TimeSpan(16, 54, 0),
                            "FUEL",
                            "HILLSIDE MOTORS",
                            "JOHANNESBU",
                            "SHELL",
                            8,
                            0,
                            7.40m,
                            200m,
                            null,
                            .58m,
                            27.03m,
                            1.55m,
                            64.59m)
                    ])
            ]);
    }
}
