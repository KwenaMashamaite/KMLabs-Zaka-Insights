using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.DTOs.Statements;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

internal abstract class BankStatementControllerIntegrationTests :
    AuthenticatedIntegrationTestBase
{
    protected abstract string RoutePrefix { get; }
    protected abstract string ExpectedOperation { get; }

    private RecordingDocumentRetentionService RetentionService =>
        Factory.GetTestService<RecordingDocumentRetentionService>();

    [Test]
    public async Task ImportStatement_WithoutAccessToken_ReturnsUnauthorized()
    {
        using var content = CreateMultipart("file", "statement.pdf", "application/pdf", [1, 2, 3]);

        var response = await Client.PostAsync(
            $"{RoutePrefix}/statements/import/pdf",
            content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(RetentionService.Imports, Is.Empty);
    }

    [Test]
    public async Task ImportStatement_WithValidPdf_PassesExactFileMetadataAndContent()
    {
        byte[] pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];
        using var request = AuthorizedMultipartRequest(
            $"{RoutePrefix}/statements/import/pdf",
            CreateMultipart("file", "July Statement.PDF", "application/pdf", pdf));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<object>(response);
        var imported = RetentionService.Imports.Single();
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.True);
            Assert.That(body.Message, Is.EqualTo("Statement imported successfully."));
            Assert.That(imported.Operation, Is.EqualTo(ExpectedOperation));
            Assert.That(imported.FileName, Is.EqualTo("July Statement.PDF"));
            Assert.That(imported.ContentType, Is.EqualTo("application/pdf"));
            Assert.That(imported.Content, Is.EqualTo(pdf));
        });
    }

    [Test]
    public async Task ImportStatement_WithoutFile_ReturnsBadRequestAndDoesNotCallService()
    {
        var multipart = new MultipartFormDataContent();
        multipart.Add(new StringContent("present"), "metadata");
        using var request = AuthorizedMultipartRequest(
            $"{RoutePrefix}/statements/import/pdf",
            multipart);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var body = await ReadAsync<Dictionary<string, string[]>>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Message, Is.EqualTo("The request is invalid."));
            Assert.That(body.Data, Has.Count.EqualTo(1));
            Assert.That(
                body.Data!.Values.SelectMany(errors => errors),
                Does.Contain("The file field is required."));
        });
        Assert.That(RetentionService.Imports, Is.Empty);
    }

    [Test]
    public async Task ImportStatement_WithEmptyFile_ReturnsBadRequestAndDoesNotCallService()
    {
        using var request = AuthorizedMultipartRequest(
            $"{RoutePrefix}/statements/import/pdf",
            CreateMultipart("file", "empty.pdf", "application/pdf", []));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await ReadAsync<object>(response)).Message, Is.EqualTo("No file uploaded."));
        Assert.That(RetentionService.Imports, Is.Empty);
    }

    [Test]
    public async Task ImportStatement_WithWrongExtension_ReturnsSupportedTypeError()
    {
        using var request = AuthorizedMultipartRequest(
            $"{RoutePrefix}/statements/import/pdf",
            CreateMultipart("file", "statement.csv", "text/csv", [1]));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Unsupported file type '.csv'. Supported types: pdf."));
        Assert.That(RetentionService.Imports, Is.Empty);
    }

    [Test]
    public async Task ImportStatement_WhenDocumentPasswordIsMissing_ReturnsFilteredBadRequest()
    {
        RetentionService.Fail("statement.pdf", new DocumentPasswordRequiredException());
        using var request = AuthorizedMultipartRequest(
            $"{RoutePrefix}/statements/import/pdf",
            CreateMultipart("file", "statement.pdf", "application/pdf", [1, 2]));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Set a document password before uploading documents."));
        Assert.That(RetentionService.Imports, Is.Empty);
    }

    [Test]
    public async Task ImportStatement_WhenDocumentIsInvalid_ReturnsFilteredBadRequest()
    {
        RetentionService.Fail(
            "invalid.pdf",
            new StatementImportValidationException("The statement format is not recognised."));
        using var request = AuthorizedMultipartRequest(
            $"{RoutePrefix}/statements/import/pdf",
            CreateMultipart("file", "invalid.pdf", "application/pdf", [1, 2]));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("The statement format is not recognised."));
    }

    [Test]
    public async Task ImportStatement_WhenRangeExists_ReturnsConflictWithSuggestedRanges()
    {
        RetentionService.Fail(
            "duplicate.pdf",
            new DuplicateStatementRangeException(
                "This statement period has already been imported.",
                [
                    new StatementDateRange(
                        new DateTime(2026, 6, 1),
                        new DateTime(2026, 6, 30)),
                    new StatementDateRange(
                        new DateTime(2026, 7, 1),
                        new DateTime(2026, 7, 31))
                ]));
        using var request = AuthorizedMultipartRequest(
            $"{RoutePrefix}/statements/import/pdf",
            CreateMultipart("file", "duplicate.pdf", "application/pdf", [1, 2]));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var body = await ReadAsync<JsonElement>(response);
        var ranges = body.Data.GetProperty("suggestedRanges");
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.False);
            Assert.That(body.Message, Is.EqualTo("This statement period has already been imported."));
            Assert.That(ranges.GetArrayLength(), Is.EqualTo(2));
            Assert.That(ranges[0].GetProperty("fromDate").GetString(), Is.EqualTo("01 Jun 2026"));
            Assert.That(ranges[0].GetProperty("toDate").GetString(), Is.EqualTo("30 Jun 2026"));
            Assert.That(ranges[1].GetProperty("fromDate").GetString(), Is.EqualTo("01 Jul 2026"));
            Assert.That(ranges[1].GetProperty("toDate").GetString(), Is.EqualTo("31 Jul 2026"));
        });
    }

    [Test]
    public async Task BulkImport_WithAllValidFiles_ReturnsPerFileResultsAndPluralSummary()
    {
        using var multipart = new MultipartFormDataContent();
        AddFile(multipart, "files", "june.pdf", "application/pdf", [1, 2]);
        AddFile(multipart, "files", "july.pdf", "application/pdf", [3, 4, 5]);
        using var request = AuthorizedMultipartRequest(
            $"{RoutePrefix}/statements/import/pdf/bulk",
            multipart);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<StatementImportBatchResult>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.True);
            Assert.That(body.Message, Is.EqualTo("2 statements imported successfully."));
            Assert.That(body.Data!.TotalCount, Is.EqualTo(2));
            Assert.That(body.Data.ImportedCount, Is.EqualTo(2));
            Assert.That(body.Data.FailedCount, Is.Zero);
            Assert.That(body.Data.Files.Select(file => file.FileName), Is.EqualTo(new[] { "june.pdf", "july.pdf" }));
            Assert.That(body.Data.Files, Has.All.Property(nameof(StatementImportFileResult.Success)).True);
            Assert.That(RetentionService.Imports.Select(item => item.Operation), Has.All.EqualTo(ExpectedOperation));
            Assert.That(RetentionService.Imports[0].Content, Is.EqualTo(new byte[] { 1, 2 }));
            Assert.That(RetentionService.Imports[1].Content, Is.EqualTo(new byte[] { 3, 4, 5 }));
        });
    }

    [Test]
    public async Task BulkImport_WithMixedResults_ReturnsSuccessAndCompleteFailureDetails()
    {
        RetentionService.Fail(
            "invalid.pdf",
            new StatementImportValidationException("Not an official bank statement."));
        RetentionService.Fail(
            "duplicate.pdf",
            new DuplicateStatementRangeException(
                "Statement range already exists.",
                [new StatementDateRange(new DateTime(2026, 7, 1), new DateTime(2026, 7, 31))]));
        using var multipart = new MultipartFormDataContent();
        AddFile(multipart, "files", "valid.pdf", "application/pdf", [1]);
        AddFile(multipart, "files", "invalid.pdf", "application/pdf", [2]);
        AddFile(multipart, "files", "duplicate.pdf", "application/pdf", [3]);
        using var request = AuthorizedMultipartRequest(
            $"{RoutePrefix}/statements/import/pdf/bulk",
            multipart);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<StatementImportBatchResult>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.True);
            Assert.That(body.Message, Is.EqualTo("1 of 3 statements imported. 2 failed."));
            Assert.That(body.Data!.TotalCount, Is.EqualTo(3));
            Assert.That(body.Data.ImportedCount, Is.EqualTo(1));
            Assert.That(body.Data.FailedCount, Is.EqualTo(2));
            Assert.That(body.Data.Files[0], Is.EqualTo(
                new StatementImportFileResult("valid.pdf", true, "Statement imported successfully.")));
            Assert.That(body.Data.Files[1], Is.EqualTo(
                new StatementImportFileResult("invalid.pdf", false, "Not an official bank statement.")));
            Assert.That(body.Data.Files[2], Is.EqualTo(
                new StatementImportFileResult("duplicate.pdf", false, "Statement range already exists.")));
            Assert.That(RetentionService.Imports.Single().FileName, Is.EqualTo("valid.pdf"));
        });
    }

    [Test]
    public async Task BulkImport_WhenEveryFileFails_ReturnsBadRequestAndErrorEnvelope()
    {
        RetentionService.Fail(
            "invalid-one.pdf",
            new StatementImportValidationException("Invalid first statement."));
        RetentionService.Fail(
            "invalid-two.pdf",
            new StatementImportValidationException("Invalid second statement."));
        using var multipart = new MultipartFormDataContent();
        AddFile(multipart, "files", "invalid-one.pdf", "application/pdf", [1]);
        AddFile(multipart, "files", "invalid-two.pdf", "application/pdf", [2]);
        using var request = AuthorizedMultipartRequest(
            $"{RoutePrefix}/statements/import/pdf/bulk",
            multipart);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var body = await ReadAsync<StatementImportBatchResult>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.False);
            Assert.That(body.Message, Is.EqualTo("No statements could be imported."));
            Assert.That(body.Data!.TotalCount, Is.EqualTo(2));
            Assert.That(body.Data.ImportedCount, Is.Zero);
            Assert.That(body.Data.FailedCount, Is.EqualTo(2));
            Assert.That(RetentionService.Imports, Is.Empty);
        });
    }

    [Test]
    public async Task BulkImport_WithOneWrongExtension_RejectsWholeRequestBeforeAnyImport()
    {
        using var multipart = new MultipartFormDataContent();
        AddFile(multipart, "files", "valid.pdf", "application/pdf", [1]);
        AddFile(multipart, "files", "invalid.csv", "text/csv", [2]);
        using var request = AuthorizedMultipartRequest(
            $"{RoutePrefix}/statements/import/pdf/bulk",
            multipart);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Unsupported file type '.csv'. Supported types: pdf."));
        Assert.That(RetentionService.Imports, Is.Empty);
    }

    protected HttpRequestMessage AuthorizedMultipartRequest(
        string path,
        MultipartFormDataContent content)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = content
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        return request;
    }

    protected static MultipartFormDataContent CreateMultipart(
        string parameterName,
        string fileName,
        string contentType,
        byte[] content)
    {
        var multipart = new MultipartFormDataContent();
        AddFile(multipart, parameterName, fileName, contentType, content);
        return multipart;
    }

    protected static void AddFile(
        MultipartFormDataContent multipart,
        string parameterName,
        string fileName,
        string contentType,
        byte[] content)
    {
        var fileContent = new ByteArrayContent(content);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        multipart.Add(fileContent, parameterName, fileName);
    }
}

[TestFixture]
[NonParallelizable]
internal sealed class CapitecBankControllerIntegrationTests :
    BankStatementControllerIntegrationTests
{
    protected override string RoutePrefix => "/api/capitec-bank";
    protected override string ExpectedOperation => "capitec-statement";
}

[TestFixture]
[NonParallelizable]
internal sealed class DiscoveryBankControllerIntegrationTests :
    BankStatementControllerIntegrationTests
{
    protected override string RoutePrefix => "/api/discovery-bank";
    protected override string ExpectedOperation => "discovery-statement";

    private RecordingDocumentRetentionService RetentionService =>
        Factory.GetTestService<RecordingDocumentRetentionService>();

    [Test]
    public async Task ImportTransactions_WithValidCsv_PassesExactFileDataAndReturnsSuccess()
    {
        var csv = Encoding.UTF8.GetBytes(
            "Date,Description,Amount\r\n2026-07-01,Salary,32500.00\r\n");
        using var request = AuthorizedMultipartRequest(
            "/api/discovery-bank/transactions/import/csv",
            CreateMultipart("file", "transactions.csv", "text/csv", csv));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<object>(response);
        var imported = RetentionService.Imports.Single();
        Assert.Multiple(() =>
        {
            Assert.That(body.Message, Is.EqualTo("Transactions imported successfully."));
            Assert.That(imported.Operation, Is.EqualTo("discovery-transactions"));
            Assert.That(imported.FileName, Is.EqualTo("transactions.csv"));
            Assert.That(imported.ContentType, Is.EqualTo("text/csv"));
            Assert.That(imported.Content, Is.EqualTo(csv));
        });
    }

    [Test]
    public async Task ImportTransactions_WithPdfExtension_ReturnsCsvValidationError()
    {
        using var request = AuthorizedMultipartRequest(
            "/api/discovery-bank/transactions/import/csv",
            CreateMultipart("file", "transactions.pdf", "application/pdf", [1, 2]));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Unsupported file type '.pdf'. Supported types: csv."));
        Assert.That(RetentionService.Imports, Is.Empty);
    }

    [Test]
    public async Task ImportTransactions_WithoutAccessToken_ReturnsUnauthorized()
    {
        using var content = CreateMultipart("file", "transactions.csv", "text/csv", [1]);

        var response = await Client.PostAsync(
            "/api/discovery-bank/transactions/import/csv",
            content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(RetentionService.Imports, Is.Empty);
    }
}
