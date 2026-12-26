using KMLabs.ZakaInsights.Agents.Clients;
using KMLabs.ZakaInsights.Agents.Models;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;
using System.Text;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class OpenAiCompatibleAgentProviderTests
{
    [TestCase(false, false, "medium")]
    [TestCase(false, false, "high")]
    [TestCase(false, true, "low")]
    [TestCase(false, true, null)]
    [TestCase(true, false, null)]
    [TestCase(true, false, "medium")]
    public async Task ResponsesClient_AlwaysUsesAppManagedHistoryAndConfiguredReasoning(
        bool hostedTools, bool interactiveOverride, string? reasoning)
    {
        using var handler = new RecordingProviderHandler();
        using var http = new HttpClient(handler);
        var provider = new TestProvider(http);
        using var client = provider.Create(new AgentProviderClientRequest(
            "test-model", hostedTools, true, interactiveOverride, reasoning));

        var options = new ChatOptions
        {
            Instructions = "Answer the question.",
            ResponseFormat = ChatResponseFormat.Json,
            Tools = [AIFunctionFactory.Create(() => "verified fact", "GetFact")]
        };
        var first = await client.GetResponseAsync(
            [new ChatMessage(ChatRole.User, "first question")], options);
        var second = await client.GetResponseAsync(
            [new ChatMessage(ChatRole.User, "first question"),
             new ChatMessage(ChatRole.Assistant, "first answer"),
             new ChatMessage(ChatRole.User, "follow-up question")], options);

        Assert.Multiple(() =>
        {
            Assert.That(first.ConversationId, Is.Null);
            Assert.That(second.ConversationId, Is.Null);
            Assert.That(first.ResponseId, Is.EqualTo("resp_test"));
            Assert.That(second.ResponseId, Is.EqualTo("resp_test"));
            Assert.That(handler.Requests, Has.Count.EqualTo(2));
            foreach (var request in handler.Requests)
            {
                Assert.That(request.Path, Does.EndWith("/responses"));
                var body = request.Body;
                Assert.That(body.GetProperty("store").GetBoolean(), Is.False);
                Assert.That(body.TryGetProperty("previous_response_id", out _), Is.False);
                Assert.That(body.TryGetProperty("conversation", out _), Is.False);
                Assert.That(body.GetProperty("instructions").GetString(), Is.EqualTo(options.Instructions));
                Assert.That(body.GetProperty("tools")[0].GetProperty("name").GetString(), Is.EqualTo("GetFact"));
                Assert.That(body.GetProperty("text").GetProperty("format").GetProperty("type").GetString(), Is.EqualTo("json_object"));
                if (reasoning is not null)
                {
                    Assert.That(body.GetProperty("reasoning").GetProperty("effort").GetString(), Is.EqualTo(reasoning));
                }
            }

            Assert.That(handler.Requests[1].Body.GetProperty("input").GetRawText(), Does.Contain("first question"));
            Assert.That(handler.Requests[1].Body.GetProperty("input").GetRawText(), Does.Contain("follow-up question"));
        });
    }

    [Test]
    public async Task HostDefaultReasoning_ChatClientAgentKeepsOwnedHistoryAcrossTurns()
    {
        using var handler = new RecordingProviderHandler();
        using var http = new HttpClient(handler);
        using var client = new TestProvider(http).Create(new AgentProviderClientRequest(
            "test-model", false, true, false, "medium"));
        var agent = new ChatClientAgent(client, new ChatClientAgentOptions
        {
            ChatHistoryProvider = new InMemoryChatHistoryProvider(),
            RequirePerServiceCallChatHistoryPersistence = true
        });
        var session = await agent.CreateSessionAsync();

        await agent.RunAsync("first question", session);
        await agent.RunAsync("follow-up question", session);

        Assert.That(handler.Requests, Has.Count.EqualTo(2));
        var followUp = handler.Requests[1].Body;
        Assert.Multiple(() =>
        {
            Assert.That(followUp.GetProperty("store").GetBoolean(), Is.False);
            Assert.That(followUp.GetProperty("input").GetRawText(), Does.Contain("first question"));
            Assert.That(followUp.GetProperty("input").GetRawText(), Does.Contain("follow-up question"));
            Assert.That(followUp.TryGetProperty("previous_response_id", out _), Is.False);
        });
    }

    [Test]
    public async Task HostDefaultReasoning_ChatClientAgentPreservesToolResultsWithoutProviderHistory()
    {
        using var handler = new RecordingProviderHandler(returnToolCall: true);
        using var http = new HttpClient(handler);
        using var client = new TestProvider(http).Create(new AgentProviderClientRequest(
            "test-model", false, true, false, "medium"));
        var calls = 0;
        var agent = new ChatClientAgent(client, new ChatClientAgentOptions
        {
            ChatOptions = new ChatOptions
            {
                Tools = [AIFunctionFactory.Create(() => { calls++; return "verified fact"; }, "GetFact")]
            },
            ChatHistoryProvider = new InMemoryChatHistoryProvider(),
            RequirePerServiceCallChatHistoryPersistence = true
        });
        var session = await agent.CreateSessionAsync();

        await agent.RunAsync("retrieve a fact", session);

        Assert.Multiple(() =>
        {
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(handler.Requests, Has.Count.EqualTo(2));
            var continuation = handler.Requests[1].Body;
            Assert.That(continuation.GetProperty("store").GetBoolean(), Is.False);
            Assert.That(continuation.GetProperty("input").GetRawText(), Does.Contain("function_call_output"));
            Assert.That(continuation.GetProperty("input").GetRawText(), Does.Contain("verified fact"));
            Assert.That(continuation.TryGetProperty("previous_response_id", out _), Is.False);
        });
    }

    [Test]
    public async Task HostedToolsWithoutOverride_UseStatelessResponsesAndRetainHostedTool()
    {
        using var handler = new RecordingProviderHandler();
        using var http = new HttpClient(handler);
        using var client = new TestProvider(http).Create(new AgentProviderClientRequest(
            "test-model", true, true, false, null));

        var response = await client.GetResponseAsync(
            [new ChatMessage(ChatRole.User, "public research")],
            new ChatOptions { Tools = [new HostedWebSearchTool()] });

        var body = handler.Requests.Single().Body;
        Assert.Multiple(() =>
        {
            Assert.That(response.ConversationId, Is.Null);
            Assert.That(body.GetProperty("store").GetBoolean(), Is.False);
            Assert.That(body.GetProperty("tools")[0].GetProperty("type").GetString(), Does.StartWith("web_search"));
        });
    }

    [Test]
    public async Task LegacyHostWithoutReasoningOrHostedTools_StillUsesChatCompletions()
    {
        using var handler = new RecordingProviderHandler();
        using var http = new HttpClient(handler);
        using var client = new TestProvider(http).Create(new AgentProviderClientRequest(
            "test-model", false, true, false, null));

        var response = await client.GetResponseAsync([new ChatMessage(ChatRole.User, "question")]);

        Assert.Multiple(() =>
        {
            Assert.That(handler.Requests.Single().Path, Does.EndWith("/chat/completions"));
            Assert.That(response.Text, Is.EqualTo("test answer"));
        });
    }

    private sealed class TestProvider(HttpClient http) : OpenAiCompatibleAgentProvider
    {
        public override string Key => "Test";
        public override bool IsInteractiveModelAvailable(string model) => true;
        public override bool SupportsPublicWebSearch(string model) => true;

        protected override OpenAIClient CreateSdkClient(bool singleAttempt)
        {
            return new OpenAIClient(new ApiKeyCredential("synthetic-key"), new OpenAIClientOptions
            {
                Endpoint = new Uri("https://example.invalid/v1"),
                Transport = new HttpClientPipelineTransport(http),
                RetryPolicy = new ClientRetryPolicy(0)
            });
        }
    }

    private sealed class RecordingProviderHandler(bool returnToolCall = false) : HttpMessageHandler
    {
        public List<(string Path, JsonElement Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            using var document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            var body = document.RootElement.Clone();
            Requests.Add((path, body));

            var stored = !body.TryGetProperty("store", out var store) || store.GetBoolean();
            var response = path.EndsWith("/responses", StringComparison.Ordinal)
                ? $$$"""
                  {"id":"resp_test","object":"response","created_at":0,"status":"completed","model":"test-model","store":{{{(stored ? "true" : "false")}}},
                   "output":[{"type":"message","id":"msg_test","role":"assistant","status":"completed","content":[{"type":"output_text","text":"{}","annotations":[]}]}],
                   "usage":{"input_tokens":1,"output_tokens":1,"total_tokens":2}}
                  """
                : """
                  {"id":"chatcmpl_test","object":"chat.completion","created":0,"model":"test-model",
                   "choices":[{"index":0,"message":{"role":"assistant","content":"test answer"},"finish_reason":"stop"}],
                   "usage":{"prompt_tokens":1,"completion_tokens":1,"total_tokens":2}}
                  """;
            if (returnToolCall && Requests.Count == 1)
            {
                response = $$$"""
                    {"id":"resp_tool","object":"response","created_at":0,"status":"completed","model":"test-model","store":{{{(stored ? "true" : "false")}}},
                     "output":[{"type":"function_call","id":"fc_test","call_id":"call_test","name":"GetFact","arguments":"{}","status":"completed"}],
                     "usage":{"input_tokens":1,"output_tokens":1,"total_tokens":2}}
                    """;
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response, Encoding.UTF8, "application/json")
            };
        }
    }
}
