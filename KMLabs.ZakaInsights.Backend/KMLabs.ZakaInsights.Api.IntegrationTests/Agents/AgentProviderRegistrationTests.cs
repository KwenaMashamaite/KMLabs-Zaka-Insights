using KMLabs.ZakaInsights.Agents.Clients;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class AgentProviderRegistrationTests
{
    [Test]
    public void OpenAiIsDefaultAndAzureRemainsExplicitlySelectable()
    {
        var open = new TestProvider("OpenAI");
        var azure = new TestProvider("AzureOpenAI");
        var registry = new AgentProviderRegistry([open, azure]);

        Assert.That(Build(new AgentOptions { ProviderCatalog = Defaults() }, registry).CreateInteractive(), Is.SameAs(open.Client));
        Assert.That(open.Requests.Single(), Is.EqualTo(new AgentProviderClientRequest("configured-default-id", false, true, false, "medium")));
        Assert.That(azure.Requests, Is.Empty);
        Assert.That(Build(new AgentOptions { Provider = "azureopenai", Model = "my-deployment" }, registry)
            .CreateHostedToolsClient(), Is.SameAs(azure.Client));
        Assert.That(azure.Requests.Single(), Is.EqualTo(new AgentProviderClientRequest("my-deployment", true, false, false, null)));
    }

    [Test]
    public void AThirdAdapterUsesHostCatalogAndSuppliesClientAndCapabilities()
    {
        var third = new TestProvider("ThirdProvider", supportsSearch: true);
        var registry = new AgentProviderRegistry([new TestProvider("OpenAI"), new TestProvider("AzureOpenAI"), third]);
        var options = new AgentOptions
        {
            Provider = "ThirdProvider",
            Model = "supported-model",
            ProviderCatalog = new()
            {
                Providers = [new() { Key = "ThirdProvider", Models = [new() { Key = "configured-key", ModelId = "supported-model", Name = "Configured" }] }]
            }
        };
        var factory = Build(options, registry);
        var catalog = new FinancialChatProviderCatalog(Microsoft.Extensions.Options.Options.Create(options), registry);

        Assert.That(factory.SupportsPublicWebSearch(), Is.True);
        Assert.That(factory.CreateHostedToolsClient(), Is.SameAs(third.Client));
        Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("ThirdProvider", "supported-model", null)), Is.True);
        Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("ThirdProvider", "arbitrary", null)), Is.False);
    }

    [Test]
    public void UnknownProviderFailsClosedRatherThanSubstitutingOpenAi()
    {
        var open = new TestProvider("OpenAI");
        var factory = Build(new AgentOptions { Provider = "unregistered", Model = "configured-model" }, new AgentProviderRegistry([open]));

        Assert.That(factory.SupportsPublicWebSearch(), Is.False);
        Assert.Throws<InvalidOperationException>(() => factory.Create());
        Assert.That(open.Requests, Is.Empty);
    }

    [Test]
    public async Task RuntimeUsesExistingSettingsServiceAndRevalidatesSavedSelection()
    {
        var settings = Substitute.For<IUserSettingsService>();
        var provider = new TestProvider("OpenAI");
        var registry = new AgentProviderRegistry([provider]);
        var catalog = new FinancialChatProviderCatalog(Microsoft.Extensions.Options.Options.Create(new AgentOptions { ProviderCatalog = Defaults() }), registry);
        var stored = new FinancialChatProviderChoice("OpenAI", "configured-default-id", "medium");
        settings.GetFinancialChatProviderOverrideAsync(default).Returns(
            Task.FromResult<FinancialChatProviderChoice?>(stored),
            Task.FromResult<FinancialChatProviderChoice?>(stored with { Model = "removed-model" }));
        var selection = new FinancialChatExecutionSelection(settings, catalog,
            NullLogger<FinancialChatExecutionSelection>.Instance);

        await selection.LoadAsync(default);
        Assert.That(selection.Current, Is.EqualTo(stored));
        await selection.LoadAsync(default);
        Assert.That(selection.Current, Is.Null);
        Assert.That(selection.IsInteractiveTurn, Is.True);
    }

    private static AgentChatClientFactory Build(AgentOptions options, AgentProviderRegistry registry) =>
        new(new FinancialChatProviderCatalog(Microsoft.Extensions.Options.Options.Create(options), registry), registry, NullLogger<AgentChatClientFactory>.Instance);

    private static AgentProviderCatalogOptions Defaults() => new()
    {
        DefaultProviderKey = "OpenAI",
        DefaultModelKey = "host-key",
        DefaultReasoningEffortKey = "medium",
        Providers = [new() { Key = "OpenAI", Models = [new()
        {
            Key = "host-key",
            ModelId = "configured-default-id",
            ReasoningEfforts = [new() { Key = "medium" }]
        }] }]
    };

    private sealed class TestProvider(string key, bool supportsSearch = false) : IAgentProviderClientFactory
    {
        public IChatClient Client { get; } = Substitute.For<IChatClient>();
        public List<AgentProviderClientRequest> Requests { get; } = [];
        public string Key => key;
        public bool IsInteractiveModelAvailable(string model) => true;
        public bool SupportsPublicWebSearch(string model) => supportsSearch;

        public IChatClient Create(AgentProviderClientRequest request)
        {
            Requests.Add(request);
            return Client;
        }
    }
}
