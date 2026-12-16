using KMLabs.ZakaInsights.Agents.Services;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class AgentRunContextTests
{
    [TestCase("web", true, AgentRunOrigin.Web)]
    [TestCase("mobile", true, AgentRunOrigin.Mobile)]
    [TestCase("system", true, AgentRunOrigin.Unknown)]
    [TestCase("web,mobile", true, AgentRunOrigin.Unknown)]
    [TestCase("mobile", false, AgentRunOrigin.Unknown)]
    [TestCase(null, true, AgentRunOrigin.Unknown)]
    public void ResolvesOnlyKnownInteractiveHints(string? hint, bool session, AgentRunOrigin expected)
    {
        using (AgentRunContext.BeginInteractive(hint, session))
        {
            Assert.That(AgentRunContext.Current, Is.EqualTo(expected));
        }

        Assert.That(AgentRunContext.Current, Is.EqualTo(AgentRunOrigin.Unknown));
    }

    [Test]
    public async Task DelegationUsesTheCurrentTurnNotAStoredConversationOrigin()
    {
        async Task<string> DelegateAsync()
        {
            await Task.Yield();
            return AgentRunContext.InstructionsForCurrentRun();
        }

        using (AgentRunContext.BeginInteractive("web", true))
        {
            Assert.That(await DelegateAsync(), Does.Contain("origin: Web"));
        }

        using (AgentRunContext.BeginInteractive("mobile", true))
        {
            Assert.That(await DelegateAsync(), Does.Contain("origin: Mobile"));
        }

        using (AgentRunContext.BeginSystem())
        {
            Assert.That(await DelegateAsync(), Does.Contain("origin: System"));
        }
    }

    [Test]
    public async Task ConcurrentRunContextsAreIsolated()
    {
        async Task<AgentRunOrigin> Turn(string platform)
        {
            using var scope = AgentRunContext.BeginInteractive(platform, true);
            await Task.Yield();
            return AgentRunContext.Current;
        }

        var origins = await Task.WhenAll(Task.Run(() => Turn("web")), Task.Run(() => Turn("mobile")));
        Assert.That(origins, Is.EqualTo(new[] { AgentRunOrigin.Web, AgentRunOrigin.Mobile }));
        Assert.That(AgentRunContext.Current, Is.EqualTo(AgentRunOrigin.Unknown));
    }
}
