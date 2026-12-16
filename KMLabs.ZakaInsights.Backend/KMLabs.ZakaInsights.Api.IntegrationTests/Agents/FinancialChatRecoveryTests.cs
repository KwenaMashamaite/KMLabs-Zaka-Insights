using KMLabs.ZakaInsights.Agents.Clients;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

/// <summary>Exercises the provider recovery boundary with controlled provider responses.</summary>
public sealed class FinancialChatRecoveryTests
{
    [Test]
    public async Task GetResponseAsync_TransientProviderFailure_RetriesOneInferenceAndReturnsOneReply()
    {
        var message = new ChatMessage(ChatRole.User, "Current question");
        var reply = new ChatResponse(new ChatMessage(ChatRole.Assistant, "Verified reply"));
        var calls = new List<ChatMessage[]>();
        var provider = Substitute.For<IChatClient>();
        provider.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                calls.Add(call.ArgAt<IEnumerable<ChatMessage>>(0).ToArray());
                return calls.Count == 1
                    ? Task.FromException<ChatResponse>(new HttpRequestException("temporary", null, HttpStatusCode.ServiceUnavailable))
                    : Task.FromResult(reply);
            });
        using var chat = CreateClient(provider, message);

        var result = await chat.GetResponseAsync([message]);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.SameAs(reply));
            Assert.That(calls, Has.Count.EqualTo(2));
            Assert.That(calls[0].Single(), Is.SameAs(message));
            Assert.That(calls[1].Single(), Is.SameAs(message));
        });
    }

    [TestCase(503, 2)]
    [TestCase(400, 1)]
    [TestCase(401, 1)]
    public void GetResponseAsync_RepeatedOrPermanentError_DoesNotStackRetries(int status, int expectedCalls)
    {
        var message = new ChatMessage(ChatRole.User, "Question");
        var provider = Substitute.For<IChatClient>();
        var calls = 0;
        provider.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                calls++;
                return Task.FromException<ChatResponse>(new HttpRequestException("provider", null, (HttpStatusCode)status));
            });
        using var chat = CreateClient(provider, message);

        Assert.ThrowsAsync<HttpRequestException>(async () => await chat.GetResponseAsync([message]));
        Assert.That(calls, Is.EqualTo(expectedCalls));
    }

    [Test]
    public void GetResponseAsync_UnknownToolOrContinuation_NeverRetries()
    {
        var message = new ChatMessage(ChatRole.User, "Question");
        var provider = Substitute.For<IChatClient>();
        var calls = 0;
        provider.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                calls++;
                return Task.FromException<ChatResponse>(new HttpRequestException("provider", null, HttpStatusCode.ServiceUnavailable));
            });
        using var chat = CreateClient(provider, message);
        var approvalOrWriteOptions = new ChatOptions
        {
            Tools = [AIFunctionFactory.Create(() => "unreachable", "UpdateBudget")]
        };

        Assert.ThrowsAsync<HttpRequestException>(async () => await chat.GetResponseAsync([message], approvalOrWriteOptions));
        Assert.ThrowsAsync<HttpRequestException>(async () => await chat.GetResponseAsync(
            [message, new ChatMessage(ChatRole.Tool, "An operation may already have been applied")]));
        Assert.That(calls, Is.EqualTo(2));
    }

    [Test]
    public async Task GetResponseAsync_ProviderIdentifiesHistoricalImage_PreservesCurrentImageAndCanonicalHistory()
    {
        var historicalImage = new DataContent(new byte[] { 1 }, "image/png");
        var currentImage = new DataContent(new byte[] { 2 }, "image/png");
        var history = new ChatMessage(ChatRole.User, [new TextContent("Yesterday"), historicalImage]);
        var current = new ChatMessage(ChatRole.User, [new TextContent("Today"), currentImage]);
        var failed = Substitute.For<PipelineResponse>();
        failed.Status.Returns(400);
        failed.Content.Returns(BinaryData.FromString(
            """{"error":{"code":"invalid_image_url","param":"messages[0].content[1].image_url"}}"""));
        var provider = Substitute.For<IChatClient>();
        var calls = new List<ChatMessage[]>();
        provider.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                calls.Add(call.ArgAt<IEnumerable<ChatMessage>>(0).ToArray());
                return calls.Count == 1
                    ? Task.FromException<ChatResponse>(new ClientResultException("invalid historical image", failed))
                    : Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Recovered")));
            });
        using var chat = CreateClient(provider, current);

        await chat.GetResponseAsync([history, current]);

        Assert.Multiple(() =>
        {
            Assert.That(calls, Has.Count.EqualTo(2));
            Assert.That(history.Contents[1], Is.SameAs(historicalImage));
            Assert.That(calls[1][0].Text, Is.EqualTo("Yesterday"));
            Assert.That(calls[1][0].Contents.OfType<DataContent>(), Is.Empty);
            Assert.That(calls[1][1], Is.SameAs(current));
            Assert.That(calls[1][1].Contents[1], Is.SameAs(currentImage));
        });
    }

    [TestCase("invalid_image_url", "messages[1].content[0].image_url")]
    [TestCase("invalid_image_url", null)]
    [TestCase("invalid_request_error", "messages[0].content[0].image_url")]
    public void TryCreate_CurrentPointOrUnconfirmedMediaError_DoesNotRemoveContent(string code, string? parameter)
    {
        var first = new ChatMessage(ChatRole.User, [new DataContent(new byte[] { 1 }, "image/png")]);
        var current = new ChatMessage(ChatRole.User, [new DataContent(new byte[] { 2 }, "image/png")]);

        Assert.That(FinancialChatHistoryMediaFallback.TryCreate([first, current], 1, code, parameter), Is.Null);
    }

    [Test]
    public void GetResponseAsync_CancellationDuringBackoff_DoesNotCallProviderAgain()
    {
        var message = new ChatMessage(ChatRole.User, "Question");
        var provider = Substitute.For<IChatClient>();
        var calls = 0;
        provider.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                calls++;
                return Task.FromException<ChatResponse>(new HttpRequestException("temporary", null, HttpStatusCode.ServiceUnavailable));
            });
        using var chat = CreateClient(provider, message);
        using var source = new CancellationTokenSource();

        var pending = chat.GetResponseAsync([message], cancellationToken: source.Token);
        source.Cancel();

        Assert.CatchAsync<OperationCanceledException>(async () => await pending);
        Assert.That(calls, Is.EqualTo(1));
    }

    private static RecoveringFinancialChatClient CreateClient(IChatClient provider, ChatMessage message)
    {
        return new RecoveringFinancialChatClient(provider, message, TimeProvider.System, NullLogger.Instance);
    }
}
