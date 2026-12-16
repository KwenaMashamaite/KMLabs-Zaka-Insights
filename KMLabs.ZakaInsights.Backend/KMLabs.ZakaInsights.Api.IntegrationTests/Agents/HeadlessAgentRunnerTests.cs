using KMLabs.ZakaInsights.Agents.Clients;
using KMLabs.ZakaInsights.Agents.Factories;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

public sealed class HeadlessAgentRunnerTests
{
    [Test]
    public async Task RunAsync_WithIndependentProvider_UsesHostModelAndOnlySuppliedTools()
    {
        var adapter = Substitute.For<IAgentProviderClientFactory>();
        adapter.Key.Returns("IndependentProvider");
        var client = Substitute.For<IChatClient>();
        adapter.Create(Arg.Any<AgentProviderClientRequest>()).Returns(client);
        ChatOptions? receivedOptions = null;
        client.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                receivedOptions = call.Arg<ChatOptions>();
                return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, " analysis ")));
            });
        var registry = new AgentProviderRegistry([adapter]);
        var catalog = new FinancialChatProviderCatalog(Microsoft.Extensions.Options.Options.Create(new AgentOptions
        {
            Provider = "IndependentProvider",
            Model = "configured-model"
        }), registry);
        var runner = new HeadlessAgentRunner(catalog, registry, NullLoggerFactory.Instance, Substitute.For<IServiceProvider>());
        var tool = AIFunctionFactory.Create(() => "prepared report", "read_report");

        var response = await runner.RunAsync("test", "analysis", "only analyze this report", "summarize", [tool]);

        Assert.Multiple(() =>
        {
            Assert.That(response, Is.EqualTo("analysis"));
            Assert.That(receivedOptions!.Tools!.OfType<AIFunction>().Select(item => item.Name), Is.EqualTo(new[] { "read_report" }));
        });
        adapter.Received(1).Create(new AgentProviderClientRequest("configured-model", false, false, false, null));
    }
}
