using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class PublicWebSearchTests
{
    [Test]
    public async Task OrdinaryChatAndDisabledCommandsNeverCreateHostedClient()
    {
        var factory = Substitute.For<IAgentChatClientFactory>();
        var settings = Substitute.For<IUserSettingsService>();
        var search = Create(factory, settings);

        Assert.That(await search.SearchIfRequestedAsync("What did I spend?", false, CancellationToken.None), Is.Null);
        var disabled = await search.SearchIfRequestedAsync("/web latest weather forecast", false, CancellationToken.None);
        Assert.That(disabled?.Summary, Does.Contain("is off"));
        factory.DidNotReceive().CreateHostedToolsClient();
    }

    [TestCase("/web find my transaction 654321", false)]
    [TestCase("/web compare account number 12345678", false)]
    [TestCase("/web compare payslip 2026", false)]
    [TestCase("/web city weather forecast", true)]
    [TestCase("/web user@example.org", false)]
    public async Task EnabledSearchDoesNotSendPrivateInputsOrAttachments(string message, bool hasAttachments)
    {
        var factory = Substitute.For<IAgentChatClientFactory>();
        var settings = Substitute.For<IUserSettingsService>();
        settings.IsFinancialChatGeneralWebSearchEnabledAsync(Arg.Any<CancellationToken>()).Returns(true);
        factory.SupportsPublicWebSearch().Returns(true);
        var result = await Create(factory, settings).SearchIfRequestedAsync(message, hasAttachments, CancellationToken.None);

        Assert.That(result?.Summary, Does.Contain("No search was sent"));
        factory.DidNotReceive().CreateHostedToolsClient();
    }

    [Test]
    public async Task UnsupportedProviderIsNotReachedEvenWhenEnabled()
    {
        var factory = Substitute.For<IAgentChatClientFactory>();
        var settings = Substitute.For<IUserSettingsService>();
        settings.IsFinancialChatGeneralWebSearchEnabledAsync(Arg.Any<CancellationToken>()).Returns(true);
        var result = await Create(factory, settings).SearchIfRequestedAsync("/web latest city weather", false, CancellationToken.None);
        Assert.That(result?.Summary, Does.Contain("does not support"));
        factory.DidNotReceive().CreateHostedToolsClient();
    }

    [Test]
    public async Task OnlyTheCurrentPublicQueryUsesTheHostedToolAndOptOutAppliesNextTurn()
    {
        var factory = Substitute.For<IAgentChatClientFactory>();
        var settings = Substitute.For<IUserSettingsService>();
        var client = Substitute.For<IChatClient>();
        factory.SupportsPublicWebSearch().Returns(true);
        factory.CreateHostedToolsClient().Returns(client);
        settings.IsFinancialChatGeneralWebSearchEnabledAsync(Arg.Any<CancellationToken>()).Returns(true, false);
        var content = new TextContent("An example forecast was published.")
        {
            Annotations =
            [
                new CitationAnnotation { Title = "Example public forecast", Url = new Uri("https://example.org/forecast") },
                new CitationAnnotation { Title = "Local only", Url = new Uri("https://127.0.0.1/private") }
            ]
        };
        client.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions>(), Arg.Any<CancellationToken>())
            .Returns(new ChatResponse(new ChatMessage(ChatRole.Assistant, [content])));
        var search = Create(factory, settings);

        var enabled = await search.SearchIfRequestedAsync("/web city weather forecast", false, CancellationToken.None);
        var disabled = await search.SearchIfRequestedAsync("/web city weather forecast", false, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(enabled?.Summary, Does.Contain("forecast"));
            Assert.That(enabled?.Sources.Select(source => source.Url), Is.EqualTo(new[] { "https://example.org/forecast" }));
            Assert.That(disabled?.Summary, Does.Contain("is off"));
        });
        await client.Received(1).GetResponseAsync(
            Arg.Is<IEnumerable<ChatMessage>>(messages => messages.Count() == 1 && messages.Single().Text == "city weather forecast"),
            Arg.Is<ChatOptions>(options => options.Tools != null && options.Tools.Count == 1 && options.Tools[0] is HostedWebSearchTool),
            Arg.Any<CancellationToken>());
    }

    private static PublicWebSearch Create(IAgentChatClientFactory factory, IUserSettingsService settings) =>
        new(factory, settings, NullLogger<PublicWebSearch>.Instance);
}
