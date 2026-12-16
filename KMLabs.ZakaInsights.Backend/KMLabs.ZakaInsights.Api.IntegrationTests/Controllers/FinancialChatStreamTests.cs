using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Api.Controllers;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using System.Text;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

/// <summary>
/// Validates the authenticated action's streaming protocol without contacting a live model.
/// </summary>
public sealed class FinancialChatStreamTests
{
    [Test]
    public async Task StreamChat_RealReportedStageAndCompletion_WritesSafeEventsAndOneStructuredReply()
    {
        using var activity = new FinancialChatActivity();
        var request = new AgentChatRequest { Message = "A private financial question", SessionId = "owned" };
        using var output = new MemoryStream();
        var agent = Substitute.For<IFinancialInsightsAgent>();
        var controller = CreateController(agent, output);
        agent.RunAsync(request.Message, request.Images, request.SessionId, Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                var ct = call.ArgAt<CancellationToken>(3);
                await activity.ReportAsync(FinancialChatActivityStage.CheckingBudgets, ct);
                await activity.ReportAsync(FinancialChatActivityStage.CheckingBudgets, ct);
                Assert.That(Encoding.UTF8.GetString(output.ToArray()), Does.Contain("checkingBudgets"));
                return new AgentChatResponse("owned", new FinancialChatResponse { Summary = "Structured response" });
            });

        await controller.StreamChat(request, activity, new FinancialChatTurnCoordinator(TimeProvider.System), new OptionsWrapper<JsonOptions>(new JsonOptions()), CancellationToken.None);

        var payload = Encoding.UTF8.GetString(output.ToArray());
        var records = payload.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.That(records, Has.Length.EqualTo(2));
        using var stage = JsonDocument.Parse(records[0]);
        using var final = JsonDocument.Parse(records[1]);
        Assert.Multiple(() =>
        {
            Assert.That(stage.RootElement.GetProperty("kind").GetString(), Is.EqualTo("activity"));
            Assert.That(stage.RootElement.GetProperty("stage").GetString(), Is.EqualTo("checkingBudgets"));
            Assert.That(final.RootElement.GetProperty("kind").GetString(), Is.EqualTo("reply"));
            Assert.That(final.RootElement.GetProperty("reply").GetProperty("sessionId").GetString(), Is.EqualTo("owned"));
            Assert.That(final.RootElement.GetProperty("reply").GetProperty("response").GetProperty("summary").GetString(),
                Is.EqualTo("Structured response"));
            Assert.That(payload, Does.Not.Contain(request.Message));
            Assert.That(controller.Response.ContentType, Is.EqualTo("application/x-ndjson"));
        });
        await agent.Received(1).RunAsync(request.Message, request.Images, request.SessionId, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task StreamChat_DeniedBeforeProgress_Returns403WithoutAnyActivity()
    {
        using var activity = new FinancialChatActivity();
        using var output = new MemoryStream();
        var agent = Substitute.For<IFinancialInsightsAgent>();
        var request = new AgentChatRequest { Message = "A question", SessionId = "not-owned" };
        agent.RunAsync(request.Message, request.Images, request.SessionId, Arg.Any<CancellationToken>())
            .Returns(Task.FromException<AgentChatResponse>(new UnauthorizedAccessException()));
        var controller = CreateController(agent, output);

        await controller.StreamChat(request, activity, new FinancialChatTurnCoordinator(TimeProvider.System), new OptionsWrapper<JsonOptions>(new JsonOptions()), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(controller.Response.StatusCode, Is.EqualTo(403));
            Assert.That(output.Length, Is.Zero);
            Assert.That(FinancialChatDiagnostics.IsReference(controller.Response.Headers[FinancialChatDiagnostics.Header].ToString()), Is.True);
        });
    }

    [Test]
    public async Task JsonChat_FailureReturnsSafeServerReferenceNotIncomingOrExceptionContent()
    {
        using var output = new MemoryStream();
        var agent = Substitute.For<IFinancialInsightsAgent>();
        var request = new AgentChatRequest { Message = "private question" };
        agent.RunAsync(request.Message, request.Images, request.SessionId, Arg.Any<CancellationToken>())
            .Returns(Task.FromException<AgentChatResponse>(new InvalidOperationException("private balance")));
        var controller = CreateController(agent, output);
        controller.Request.Headers[FinancialChatDiagnostics.Header] = "private@example.com";

        using var activity = new FinancialChatActivity();
        var response = await controller.Chat(request, activity, new FinancialChatTurnCoordinator(TimeProvider.System), CancellationToken.None);
        var reference = controller.Response.Headers[FinancialChatDiagnostics.Header].ToString();

        Assert.That(response.Result, Is.TypeOf<StatusCodeResult>());
        Assert.That(((StatusCodeResult)response.Result!).StatusCode, Is.EqualTo(500));
        Assert.That(FinancialChatDiagnostics.IsReference(reference), Is.True);
        Assert.That(output.Length, Is.Zero);
    }

    private static AgentController CreateController(IFinancialInsightsAgent agent, Stream output)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = output;
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns("test-owner");
        return new AgentController(
            agent,
            NullLogger<AgentController>.Instance,
            Substitute.For<IChatHistoryService>(),
            currentUser)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }
}
