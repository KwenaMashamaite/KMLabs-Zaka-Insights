using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DataAccess.Documents.Enums;
using KMLabs.ZakaInsights.DTOs.Agent;
using KMLabs.ZakaInsights.DTOs.Documents;
using KMLabs.ZakaInsights.DTOs.Features;
using KMLabs.ZakaInsights.DTOs.Salary;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

[TestFixture]
[NonParallelizable]
internal sealed class AgentControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    [SetUp]
    public void ConfigureAgent()
    {
        Factory.ChatHistoryService.PersistentStorageEnabled.Returns(true);
        Factory.ChatHistoryService
            .ListAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(
            [
                new AgentChatSessionSummary
                {
                    SessionId = "session-42",
                    Title = "September spending",
                    UpdatedAt = new DateTime(2026, 10, 1, 8, 30, 0, DateTimeKind.Utc)
                }
            ]);
        Factory.FinancialInsightsAgent
            .RunAsync(
                Arg.Any<string>(),
                Arg.Any<IReadOnlyList<AgentChatImage>>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(new AgentChatResponse(
                "session-42",
                new FinancialChatResponse
                {
                    Summary = "Your spending is on track."
                }));
    }

    [TestCase("GET", "/api/agent/sessions")]
    [TestCase("GET", "/api/agent/sessions/session-42")]
    [TestCase("PUT", "/api/agent/sessions/session-42/title")]
    [TestCase("DELETE", "/api/agent/sessions/session-42")]
    public async Task HistoryEndpoint_WithoutAccessToken_ReturnsUnauthorized(
        string method,
        string path)
    {
        var response = await Client.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), path));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task UpdateSessionTitle_WhenOwnedSessionExists_ForwardsCompleteTitleAndReturnsNoContent()
    {
        Factory.ChatHistoryService
            .UpdateTitleAsync(
                Arg.Any<string>(),
                "session-42",
                "My debt overview",
                Arg.Any<CancellationToken>())
            .Returns(true);
        using var request = AuthorizedRequest(
            HttpMethod.Put,
            "/api/agent/sessions/session-42/title");
        request.Content = JsonContent.Create(new UpdateAgentChatSessionTitleRequest
        {
            Title = "My debt overview"
        });

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        _ = Factory.ChatHistoryService.Received(1)
            .UpdateTitleAsync(
                Arg.Any<string>(),
                "session-42",
                "My debt overview",
                Arg.Any<CancellationToken>());
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task UpdateSessionTitle_WhenTitleIsInvalid_ReturnsBadRequestWithoutUpdatingHistory(
        string title)
    {
        using var request = AuthorizedRequest(
            HttpMethod.Put,
            "/api/agent/sessions/session-42/title");
        request.Content = JsonContent.Create(new UpdateAgentChatSessionTitleRequest
        {
            Title = title
        });

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        _ = Factory.ChatHistoryService.DidNotReceiveWithAnyArgs()
            .UpdateTitleAsync(default!, default!, default!, default);
    }

    [Test]
    public async Task GetSessions_WhenPersistenceEnabled_ReturnsOwnedSessionSummaries()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/agent/sessions");

        var response = await Client.SendAsync(request);
        var result = await response.Content.ReadFromJsonAsync<AgentChatHistoryState>();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.PersistentStorageEnabled, Is.True);
            Assert.That(result.Sessions, Has.Count.EqualTo(1));
            Assert.That(result.Sessions[0].SessionId, Is.EqualTo("session-42"));
            Assert.That(result.Sessions[0].Title, Is.EqualTo("September spending"));
        });
        _ = Factory.ChatHistoryService.Received(1)
            .ListAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetSession_WhenOwnedSessionExists_ReturnsCompleteTranscript()
    {
        var expected = new AgentChatSession
        {
            SessionId = "session-42",
            Title = "September spending",
            UpdatedAt = new DateTime(2026, 10, 1, 8, 30, 0, DateTimeKind.Utc),
            Messages =
            [
                new AgentChatHistoryMessage
                {
                    IsUser = true,
                    Text = "Show September spending"
                },
                new AgentChatHistoryMessage
                {
                    Response = new FinancialChatResponse
                    {
                        Summary = "You spent R1,250.00 in September."
                    }
                }
            ]
        };
        Factory.ChatHistoryService
            .GetTranscriptAsync(
                Arg.Any<string>(),
                "session-42",
                Arg.Any<CancellationToken>())
            .Returns(expected);
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/agent/sessions/session-42");

        var response = await Client.SendAsync(request);
        var result = await response.Content.ReadFromJsonAsync<AgentChatSession>();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.SessionId, Is.EqualTo(expected.SessionId));
            Assert.That(result.Title, Is.EqualTo(expected.Title));
            Assert.That(result.Messages, Has.Count.EqualTo(2));
            Assert.That(result.Messages[0].Text, Is.EqualTo("Show September spending"));
            Assert.That(
                result.Messages[1].Response!.Summary,
                Is.EqualTo("You spent R1,250.00 in September."));
        });
    }

    [Test]
    public async Task DeleteSession_WhenOwnedSessionExists_PermanentlyDeletesIt()
    {
        Factory.ChatHistoryService
            .DeleteAsync(
                Arg.Any<string>(),
                "session-42",
                Arg.Any<CancellationToken>())
            .Returns(true);
        using var request = AuthorizedRequest(
            HttpMethod.Delete,
            "/api/agent/sessions/session-42");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        _ = Factory.ChatHistoryService.Received(1)
            .DeleteAsync(
                Arg.Any<string>(),
                "session-42",
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Chat_WithoutAccessToken_ReturnsUnauthorized()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/agent/chat",
            new AgentChatRequest { Message = "How am I doing?" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        _ = Factory.FinancialInsightsAgent.DidNotReceiveWithAnyArgs()
            .RunAsync(default!, default!, default, default);
    }

    [Test]
    public async Task Chat_WithValidMessage_ReturnsCompleteStructuredResponse()
    {
        var structuredResponse = new AgentChatResponse(
            "session-42",
            new FinancialChatResponse
            {
                Summary = "You spent R1,490.00 across the selected dates.",
                Metrics =
                [
                    new FinancialChatMetric
                    {
                        Label = "Money out",
                        Value = "R1,490.00",
                        Context = "Across 3 days",
                        Tone = FinancialChatTone.Warning
                    },
                    new FinancialChatMetric
                    {
                        Label = "Money in",
                        Value = "R31,835.26",
                        Tone = FinancialChatTone.Positive
                    }
                ],
                Table = new FinancialChatTable
                {
                    Title = "Daily movement",
                    Columns = ["Date", "Money out", "Fees"],
                    Rows =
                    [
                        new FinancialChatTableRow { Values = ["25 May 2026", "R1,002.19", "R2.00"] },
                        new FinancialChatTableRow { Values = ["26 May 2026", "R351.93", "R0.00"] }
                    ]
                },
                Details = ["Most spending was family support."],
                Highlights =
                [
                    new FinancialChatHighlight
                    {
                        Title = "Largest outgoing",
                        Detail = "Family Support was R1,000.00.",
                        Tone = FinancialChatTone.Neutral
                    }
                ],
                RelatedPage = new FinancialChatRelatedPage
                {
                    Label = "View transactions",
                    Page = FinancialChatPage.Transactions,
                    TransactionReferences =
                    [
                        new FinancialChatTransactionReference
                        {
                            Provider = "capitec",
                            TransactionId = 42,
                            Date = new DateTime(2026, 5, 25)
                        }
                    ]
                }
            });

        Factory.FinancialInsightsAgent
            .RunAsync("Show progress", Arg.Any<IReadOnlyList<AgentChatImage>>(), "existing-session", Arg.Any<CancellationToken>())
            .Returns(structuredResponse);
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/agent/chat",
            new AgentChatRequest
            {
                Message = "Show progress",
                SessionId = "existing-session"
            });

        var response = await Client.SendAsync(request);
        var result = await response.Content.ReadFromJsonAsync<AgentChatResponse>();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content.Headers.ContentType!.MediaType, Is.EqualTo("application/json"));
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.SessionId, Is.EqualTo("session-42"));
            Assert.That(result.Response.Summary, Is.EqualTo(structuredResponse.Response.Summary));
            Assert.That(result.Response.Metrics.Select(metric => metric.Value), Is.EqualTo(new[] { "R1,490.00", "R31,835.26" }));
            Assert.That(result.Response.Metrics[0].Tone, Is.EqualTo(FinancialChatTone.Warning));
            Assert.That(result.Response.Table!.Title, Is.EqualTo("Daily movement"));
            Assert.That(result.Response.Table.Columns, Is.EqualTo(new[] { "Date", "Money out", "Fees" }));
            Assert.That(result.Response.Table.Rows[1].Values, Is.EqualTo(new[] { "26 May 2026", "R351.93", "R0.00" }));
            Assert.That(result.Response.Details, Is.EqualTo(new[] { "Most spending was family support." }));
            Assert.That(result.Response.Highlights.Single().Detail, Is.EqualTo("Family Support was R1,000.00."));
            Assert.That(result.Response.RelatedPage!.Page, Is.EqualTo(FinancialChatPage.Transactions));
            Assert.That(result.Response.RelatedPage.TransactionReferences.Single().Provider, Is.EqualTo("capitec"));
            Assert.That(result.Response.RelatedPage.TransactionReferences.Single().TransactionId, Is.EqualTo(42));
            Assert.That(result.Response.RelatedPage.TransactionReferences.Single().Date, Is.EqualTo(new DateTime(2026, 5, 25)));
        });
        _ = Factory.FinancialInsightsAgent.Received(1)
            .RunAsync(
                "Show progress",
                Arg.Is<IReadOnlyList<AgentChatImage>>(images => images.Count == 0),
                "existing-session",
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Chat_WithThreeImages_ForwardsCompleteImagesToAgent()
    {
        AgentChatImage[] images =
        [
            new()
            {
                FileName = "transactions.png",
                MediaType = "image/png",
                Data = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01]
            },
            new()
            {
                FileName = "receipt.jpg",
                MediaType = "image/jpeg",
                Data = [0xFF, 0xD8, 0xFF, 0x02]
            },
            new()
            {
                FileName = "statement.gif",
                MediaType = "image/gif",
                Data = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x03]
            }
        ];
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/agent/chat",
            new AgentChatRequest
            {
                Message = "Summarise these transactions",
                Images = images,
                SessionId = "existing-session"
            });

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        _ = Factory.FinancialInsightsAgent.Received(1)
            .RunAsync(
                "Summarise these transactions",
                Arg.Is<IReadOnlyList<AgentChatImage>>(received =>
                    received.Count == AgentChatRequest.MaximumImageCount &&
                    received.Select(image => image.FileName).SequenceEqual(images.Select(image => image.FileName)) &&
                    received.Select(image => image.MediaType).SequenceEqual(images.Select(image => image.MediaType)) &&
                    received.Zip(images).All(pair => pair.First.Data.SequenceEqual(pair.Second.Data))),
                "existing-session",
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Chat_WithImageOnly_ForwardsRequestToAgent()
    {
        var image = new AgentChatImage
        {
            FileName = "transactions.jpg",
            MediaType = "image/jpeg",
            Data = [0xFF, 0xD8, 0xFF, 0x01]
        };
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/agent/chat",
            new AgentChatRequest
            {
                Images = [image]
            });

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        _ = Factory.FinancialInsightsAgent.Received(1)
            .RunAsync(
                string.Empty,
                Arg.Is<IReadOnlyList<AgentChatImage>>(received =>
                    received.Count == 1 && received[0].Data.SequenceEqual(image.Data)),
                null,
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Chat_WhenAgentFails_ReturnsSafeInternalServerError()
    {
        Factory.FinancialInsightsAgent
            .RunAsync("fail", Arg.Any<IReadOnlyList<AgentChatImage>>(), null, Arg.Any<CancellationToken>())
            .Returns<AgentChatResponse>(_ => throw new InvalidOperationException("Agent failed safely."));
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/agent/chat",
            new AgentChatRequest { Message = "fail" });

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
        var reference = response.Headers.GetValues(
            KMLabs.ZakaInsights.Agents.Services.FinancialChatDiagnostics.Header).Single();
        var body = await response.Content.ReadAsStringAsync();
        Assert.Multiple(() =>
        {
            Assert.That(KMLabs.ZakaInsights.Agents.Services.FinancialChatDiagnostics.IsReference(reference), Is.True);
            Assert.That(body, Does.Not.Contain("Agent failed safely."));
        });
    }

    [Test]
    public async Task Chat_WhenSessionBelongsToDifferentUser_ReturnsForbidden()
    {
        Factory.FinancialInsightsAgent
            .RunAsync(
                "Continue",
                Arg.Any<IReadOnlyList<AgentChatImage>>(),
                "another-users-session",
                Arg.Any<CancellationToken>())
            .Returns<AgentChatResponse>(_ => throw new UnauthorizedAccessException(
                "The chat session is not available for this user."));
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/agent/chat",
            new AgentChatRequest
            {
                Message = "Continue",
                SessionId = "another-users-session"
            });

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Chat_WithMissingMessage_ReturnsBadRequestBeforeAgentRuns()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/agent/chat",
            new AgentChatRequest { Message = "" });

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        _ = Factory.FinancialInsightsAgent.DidNotReceiveWithAnyArgs()
            .RunAsync(default!, default!, default, default);
    }

    [Test]
    public async Task Chat_WithImageContentThatDoesNotMatchMediaType_ReturnsBadRequestBeforeAgentRuns()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/agent/chat",
            new AgentChatRequest
            {
                Images =
                [
                    new AgentChatImage
                    {
                        FileName = "transactions.png",
                        MediaType = "image/png",
                        Data = [0xFF, 0xD8, 0xFF]
                    }
                ]
            });

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        _ = Factory.FinancialInsightsAgent.DidNotReceiveWithAnyArgs()
            .RunAsync(default!, default!, default, default);
    }

    [Test]
    public async Task Chat_WithMoreThanThreeImages_ReturnsBadRequestBeforeAgentRuns()
    {
        var images = Enumerable.Range(1, AgentChatRequest.MaximumImageCount + 1)
            .Select(index => new AgentChatImage
            {
                FileName = $"transactions-{index}.png",
                MediaType = "image/png",
                Data = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, (byte)index]
            })
            .ToArray();
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/agent/chat",
            new AgentChatRequest { Images = images });

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        _ = Factory.FinancialInsightsAgent.DidNotReceiveWithAnyArgs()
            .RunAsync(default!, default!, default, default);
    }
}

[TestFixture]
[NonParallelizable]
internal sealed class DocumentsControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    private static readonly byte[] GeneratedBytes = [0x25, 0x50, 0x44, 0x46];
    private static readonly byte[] StoredBytes = [1, 3, 5, 7];

    [SetUp]
    public void ConfigureDocuments()
    {
        Factory.DocumentGenerationService
            .GetAvailableDocumentsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new GeneratedDocumentInfo(
                    "budget-41",
                    "July budget",
                    "25 June to 24 July",
                    "budget-july.pdf",
                    "application/pdf",
                    new DateTime(2026, 6, 25),
                    new DateTime(2026, 7, 24))
            ]);
        Factory.DocumentGenerationService
            .GenerateAsync(
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(new GeneratedDocument("budget-july.pdf", "application/pdf", GeneratedBytes));
        Factory.DocumentService
            .GetStoredDocumentsAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<StoredDocumentInfo>());
        Factory.DocumentService
            .GetAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new DocumentDownload(StoredBytes, "application/pdf", "source.pdf"));
        Factory.BudgetDocumentDeliveryService
            .QueueAsync(
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        Factory.BudgetDocumentDeliveryService
            .QueueCurrentAsync(Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    [TestCase("GET", "/api/documents")]
    [TestCase("GET", "/api/documents/budget-41")]
    [TestCase("GET", "/api/documents/stored/17")]
    [TestCase("POST", "/api/documents/budget-41/email")]
    [TestCase("POST", "/api/documents/budget/current/email")]
    public async Task Endpoint_WithoutAccessToken_ReturnsUnauthorized(string method, string path)
    {
        var response = await Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task GetAvailable_ReturnsCompleteDocumentMetadata()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/documents");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var document = (await ReadAsync<IReadOnlyList<GeneratedDocumentInfo>>(response)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(document.Id, Is.EqualTo("budget-41"));
            Assert.That(document.Name, Is.EqualTo("July budget"));
            Assert.That(document.Description, Is.EqualTo("25 June to 24 July"));
            Assert.That(document.FileName, Is.EqualTo("budget-july.pdf"));
            Assert.That(document.PeriodStart, Is.EqualTo(new DateTime(2026, 6, 25)));
            Assert.That(document.PeriodEnd, Is.EqualTo(new DateTime(2026, 7, 24)));
            Assert.That(document.Kind, Is.EqualTo(DocumentKind.Budget));
            Assert.That(document.IsStored, Is.False);
        });
    }

    [Test]
    public async Task GetAvailable_WithRetainedDocuments_ReturnsAllSupportedKindsNewestFirst()
    {
        Factory.DocumentService
            .GetStoredDocumentsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new StoredDocumentInfo(
                    17,
                    DocumentType.PaySlip,
                    "sage-july.pdf",
                    "application/pdf",
                    "Sage",
                    new DateTime(2026, 7, 1),
                    new DateTime(2026, 7, 25, 10, 0, 0, DateTimeKind.Utc)),
                new StoredDocumentInfo(
                    18,
                    DocumentType.Statement,
                    "capitec-august.pdf",
                    "application/pdf",
                    "Capitec Bank",
                    new DateTime(2026, 8, 1),
                    new DateTime(2026, 8, 25, 10, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 8, 4),
                    new DateTime(2026, 9, 3))
            ]);
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/documents");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var documents = (await ReadAsync<IReadOnlyList<GeneratedDocumentInfo>>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(documents.Select(document => document.Kind), Is.EqualTo(new[]
            {
                DocumentKind.Statement,
                DocumentKind.PaySlip,
                DocumentKind.Budget
            }));
            Assert.That(documents[0].Id, Is.EqualTo("18"));
            Assert.That(documents[0].Name, Is.EqualTo("Statement | August 2026"));
            Assert.That(documents[0].Description, Is.EqualTo("Capitec Bank · 04 Aug 2026 - 03 Sep 2026"));
            Assert.That(documents[0].FileName, Is.EqualTo("capitec-august.pdf"));
            Assert.That(documents[0].ContentType, Is.EqualTo("application/pdf"));
            Assert.That(documents[0].PeriodStart, Is.EqualTo(new DateTime(2026, 8, 4)));
            Assert.That(documents[0].PeriodEnd, Is.EqualTo(new DateTime(2026, 9, 3)));
            Assert.That(documents[0].IsStored, Is.True);
            Assert.That(documents[1].Name, Is.EqualTo("Payslip | July 2026"));
            Assert.That(documents[1].FileName, Is.EqualTo("sage-july.pdf"));
            Assert.That(documents[1].Description, Is.EqualTo("Sage \u00B7 July 2026"));
        });
    }

    [TestCase(false, "inline")]
    [TestCase(true, "attachment")]
    public async Task Generate_ReturnsExactBytesAndDisposition(
        bool download,
        string disposition)
    {
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            $"/api/documents/budget-41?download={download}");

        var response = await Client.SendAsync(request);
        var content = await response.Content.ReadAsByteArrayAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.Multiple(() =>
        {
            Assert.That(response.Content.Headers.ContentType!.MediaType, Is.EqualTo("application/pdf"));
            Assert.That(response.Content.Headers.ContentDisposition!.DispositionType, Is.EqualTo(disposition));
            Assert.That(response.Content.Headers.ContentDisposition.FileName, Is.EqualTo("budget-july.pdf"));
            Assert.That(content, Is.EqualTo(GeneratedBytes));
        });
        await Factory.DocumentGenerationService.Received(1).GenerateAsync(
            "budget-41",
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Generate_WhenDocumentDoesNotExist_ReturnsNotFound()
    {
        Factory.DocumentGenerationService
            .GenerateAsync("missing", Arg.Any<CancellationToken>())
            .Returns<GeneratedDocument>(_ => throw new KeyNotFoundException());
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/documents/missing");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Generate_WhenDocumentCannotBeProduced_ReturnsErrorEnvelope()
    {
        Factory.DocumentGenerationService
            .GenerateAsync("locked", Arg.Any<CancellationToken>())
            .Returns<GeneratedDocument>(_ => throw new InvalidOperationException("Finalize the budget first."));
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/documents/locked");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Finalize the budget first."));
    }

    [Test]
    public async Task GetStored_ReturnsExactBytesAndDownloadMetadata()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/documents/stored/17?download=true");

        var response = await Client.SendAsync(request);
        var content = await response.Content.ReadAsByteArrayAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.Multiple(() =>
        {
            Assert.That(response.Content.Headers.ContentDisposition!.DispositionType, Is.EqualTo("attachment"));
            Assert.That(response.Content.Headers.ContentDisposition.FileName, Is.EqualTo("source.pdf"));
            Assert.That(content, Is.EqualTo(StoredBytes));
        });
        await Factory.DocumentService.Received(1).GetAsync(17, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetStored_WhenMissing_ReturnsNotFound()
    {
        Factory.DocumentService
            .GetAsync(404, Arg.Any<CancellationToken>())
            .Returns<DocumentDownload>(_ => throw new KeyNotFoundException());
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/documents/stored/404");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Email_QueuesDocumentAndReturnsAccepted()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/documents/budget-41/email");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
        var body = await ReadAsync<bool>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Data, Is.True);
            Assert.That(
                body.Message,
                Is.EqualTo("The document will be sent to your registered email address shortly."));
        });
        await Factory.BudgetDocumentDeliveryService.Received(1).QueueAsync(
            "budget-41",
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Email_WhenDeliveryIsInvalid_ReturnsBadRequest()
    {
        Factory.BudgetDocumentDeliveryService
            .QueueAsync(
                "budget-41",
                Arg.Any<CancellationToken>())
            .Returns(_ => throw new InvalidOperationException("Document password is required."));
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/documents/budget-41/email");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Document password is required."));
    }

    [Test]
    public async Task Email_WhenDocumentDoesNotExist_ReturnsNotFound()
    {
        Factory.BudgetDocumentDeliveryService
            .QueueAsync(
                "budget-404",
                Arg.Any<CancellationToken>())
            .Returns(_ => throw new KeyNotFoundException("The requested document was not found."));
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/documents/budget-404/email");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task EmailCurrentBudget_QueuesNonPersistedProgressReport()
    {
        Factory.BudgetDocumentDeliveryService
            .QueueCurrentAsync(Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/documents/budget/current/email");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
        var body = await ReadAsync<bool>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Data, Is.True);
            Assert.That(
                body.Message,
                Is.EqualTo(
                    "Your budget progress report will be sent to your registered email address shortly."));
        });
        await Factory.BudgetDocumentDeliveryService.Received(1)
            .QueueCurrentAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task EmailCurrentBudget_WhenThereIsNoActiveBudget_ReturnsBadRequest()
    {
        Factory.BudgetDocumentDeliveryService
            .QueueCurrentAsync(Arg.Any<CancellationToken>())
            .Returns(_ => throw new InvalidOperationException(
                "There is no active budget available to report on."));
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/documents/budget/current/email");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("There is no active budget available to report on."));
    }
}

[TestFixture]
[NonParallelizable]
internal sealed class FeaturesControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    [Test]
    public async Task Get_WithoutAccessToken_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/api/features");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Get_ReturnsEveryClientVisibleFeatureAndConfiguredState(bool enabled)
    {
        Factory.FeatureAvailabilityService
            .IsEnabledAsync(FeatureNames.AdvancedBudgetReports, Arg.Any<CancellationToken>())
            .Returns(enabled);
        Factory.FeatureAvailabilityService
            .IsEnabledAsync(FeatureNames.OnDemandDocumentEmails, Arg.Any<CancellationToken>())
            .Returns(!enabled);
        Factory.FeatureAvailabilityService
            .IsEnabledAsync(FeatureNames.PersistPaySlipDocuments, Arg.Any<CancellationToken>())
            .Returns(enabled);
        Factory.FeatureAvailabilityService
            .IsEnabledAsync(FeatureNames.PersistBankStatementDocuments, Arg.Any<CancellationToken>())
            .Returns(!enabled);
        Factory.FeatureAvailabilityService
            .IsEnabledAsync(FeatureNames.PersistTransactionImportDocuments, Arg.Any<CancellationToken>())
            .Returns(enabled);
        Factory.FeatureAvailabilityService
            .IsEnabledAsync(FeatureNames.PersistBenefitStatementDocuments, Arg.Any<CancellationToken>())
            .Returns(!enabled);
        Factory.FeatureAvailabilityService
            .IsEnabledAsync(FeatureNames.PersistCarFinanceStatementDocuments, Arg.Any<CancellationToken>())
            .Returns(enabled);
        Factory.FeatureAvailabilityService
            .IsEnabledAsync(FeatureNames.PersistBudgetReportDocuments, Arg.Any<CancellationToken>())
            .Returns(enabled);
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/features");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<IReadOnlyCollection<FeatureState>>(response);
        Assert.That(
            body.Data,
            Is.EqualTo(new[]
            {
                new FeatureState(FeatureNames.AdvancedBudgetReports, enabled),
                new FeatureState(FeatureNames.OnDemandDocumentEmails, !enabled),
                new FeatureState(FeatureNames.PersistPaySlipDocuments, enabled),
                new FeatureState(FeatureNames.PersistBankStatementDocuments, !enabled),
                new FeatureState(FeatureNames.PersistTransactionImportDocuments, enabled),
                new FeatureState(FeatureNames.PersistBenefitStatementDocuments, !enabled),
                new FeatureState(FeatureNames.PersistCarFinanceStatementDocuments, enabled),
                new FeatureState(FeatureNames.PersistBudgetReportDocuments, enabled)
            }));
        await Factory.FeatureAvailabilityService.Received(1).IsEnabledAsync(
            FeatureNames.AdvancedBudgetReports,
            Arg.Any<CancellationToken>());
        await Factory.FeatureAvailabilityService.Received(1).IsEnabledAsync(
            FeatureNames.OnDemandDocumentEmails,
            Arg.Any<CancellationToken>());
        await Factory.FeatureAvailabilityService.Received(1).IsEnabledAsync(
            FeatureNames.PersistCarFinanceStatementDocuments,
            Arg.Any<CancellationToken>());
    }
}

[TestFixture]
[NonParallelizable]
internal sealed class SalaryControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    private RecordingDocumentRetentionService Retention =>
        Factory.GetTestService<RecordingDocumentRetentionService>();

    [SetUp]
    public void ConfigureSalary()
    {
        Factory.SalaryService
            .GetPaySlipsAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns([CreatePaySlip()]);
        Factory.SalaryService
            .DeletePaySlipAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        Factory.DocumentService
            .DeleteAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    [TestCase("GET", "/api/salary/payslips")]
    [TestCase("POST", "/api/salary/payslips/import/acme")]
    [TestCase("DELETE", "/api/salary/payslips/9")]
    public async Task Endpoint_WithoutAccessToken_ReturnsUnauthorized(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        var response = await Client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task GetPaySlips_ForwardsSearchAndReturnsCompletePayslipData()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/salary/payslips?search=July%20salary");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var paySlip = (await ReadAsync<IReadOnlyList<PaySlip>>(response)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(paySlip.Id, Is.EqualTo(9));
            Assert.That(paySlip.Provider, Is.EqualTo("acme"));
            Assert.That(paySlip.CostToCompany, Is.EqualTo(45_000m));
            Assert.That(paySlip.GrossPay, Is.EqualTo(40_000m));
            Assert.That(paySlip.TotalDeductions, Is.EqualTo(10_500m));
            Assert.That(paySlip.NettPay, Is.EqualTo(29_500m));
            Assert.That(paySlip.Earnings.Single().Name, Is.EqualTo("Basic salary"));
            Assert.That(paySlip.Deductions.Single().Amount, Is.EqualTo(7_500m));
        });
        await Factory.SalaryService.Received(1).GetPaySlipsAsync(
            "July salary",
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ImportPaySlip_PassesProviderFileMetadataAndExactBytes()
    {
        var bytes = Encoding.UTF8.GetBytes("payslip-pdf");
        using var request = AuthorizedMultipartRequest(
            "/api/salary/payslips/import/acme",
            "july.pdf",
            "application/pdf",
            bytes);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var imported = Retention.Imports.Single();
        Assert.Multiple(() =>
        {
            Assert.That(imported.Operation, Is.EqualTo("payslip:acme"));
            Assert.That(imported.FileName, Is.EqualTo("july.pdf"));
            Assert.That(imported.ContentType, Is.EqualTo("application/pdf"));
            Assert.That(imported.Content, Is.EqualTo(bytes));
        });
    }

    [Test]
    public async Task ImportPaySlip_WithWrongExtension_ReturnsValidationErrorBeforeImport()
    {
        using var request = AuthorizedMultipartRequest(
            "/api/salary/payslips/import/acme",
            "july.csv",
            "text/csv",
            [1]);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Unsupported file type '.csv'. Supported types: pdf."));
        Assert.That(Retention.Imports, Is.Empty);
    }

    [Test]
    public async Task ImportPaySlip_WhenParserRejectsDocument_ReturnsBadRequest()
    {
        Retention.Fail(
            "invalid.pdf",
            new StatementImportValidationException("The payslip is not recognised."));
        using var request = AuthorizedMultipartRequest(
            "/api/salary/payslips/import/acme",
            "invalid.pdf",
            "application/pdf",
            [1]);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("The payslip is not recognised."));
    }

    [Test]
    public async Task DeletePaySlip_DeletesSalaryDataAndAssociatedStoredDocument()
    {
        using var request = AuthorizedRequest(HttpMethod.Delete, "/api/salary/payslips/9");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Factory.SalaryService.Received(1).DeletePaySlipAsync(9, Arg.Any<CancellationToken>());
        await Factory.DocumentService.Received(1).DeleteAsync(
            Arg.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 77 })),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DeletePaySlip_WithoutStoredDocument_DoesNotDeleteDocument()
    {
        Factory.SalaryService
            .GetPaySlipsAsync(null, Arg.Any<CancellationToken>())
            .Returns([CreatePaySlip() with { DocumentId = null }]);
        using var request = AuthorizedRequest(HttpMethod.Delete, "/api/salary/payslips/9");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Factory.DocumentService.DidNotReceiveWithAnyArgs()
            .DeleteAsync(default!, default);
    }

    private HttpRequestMessage AuthorizedMultipartRequest(
        string path,
        string fileName,
        string contentType,
        byte[] bytes)
    {
        var multipart = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        multipart.Add(file, "file", fileName);
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = multipart };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        return request;
    }

    private static PaySlip CreatePaySlip() =>
        new(
            9,
            "acme",
            new DateTime(2026, 7, 1),
            45_000m,
            40_000m,
            10_500m,
            29_500m,
            new DateTime(2026, 7, 24, 8, 30, 0, DateTimeKind.Utc),
            77,
            [new PaySlipItem(1, "Retirement", null, 5_000m)],
            [new PaySlipItem(2, "Basic salary", null, 40_000m)],
            [new PaySlipItem(3, "PAYE", null, 7_500m)]);
}
