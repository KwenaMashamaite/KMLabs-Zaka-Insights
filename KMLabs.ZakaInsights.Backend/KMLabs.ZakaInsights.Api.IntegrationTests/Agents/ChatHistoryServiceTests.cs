using KMLabs.ZakaInsights.Agents.Extensions;
using KMLabs.ZakaInsights.Agents.History;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class ChatHistoryServiceTests
{
    [Test]
    public async Task ReadAsync_OwnerRequestsSession_ReturnsCompleteHistory()
    {
        var service = CreateService();
        var sessionId = await service.CreateAsync("user-a");
        ChatMessage[] messages =
        [
            new(ChatRole.User, "How was my spending?"),
            new(ChatRole.Assistant, "Your spending was R1,250.00.")
        ];
        await service.AppendAsync("user-a", sessionId, messages);

        var restored = await service.ReadAsync("user-a", sessionId);

        Assert.Multiple(() =>
        {
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored, Has.Count.EqualTo(2));
            Assert.That(restored![0].Role, Is.EqualTo(ChatRole.User));
            Assert.That(restored[0].Text, Is.EqualTo("How was my spending?"));
            Assert.That(restored[1].Role, Is.EqualTo(ChatRole.Assistant));
            Assert.That(restored[1].Text, Is.EqualTo("Your spending was R1,250.00."));
        });
    }

    [Test]
    public async Task ReadAsync_DifferentUserRequestsSession_RejectsAccess()
    {
        var service = CreateService();
        var sessionId = await service.CreateAsync("user-a");
        await service.AppendAsync(
            "user-a",
            sessionId,
            [new ChatMessage(ChatRole.User, "Show my private balances.")]);

        var exception = Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await service.ReadAsync("user-b", sessionId));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The chat session is not available for this user."));
    }

    [Test]
    public async Task AppendAsync_DifferentUserTargetsSession_RejectsWriteAndPreservesHistory()
    {
        var service = CreateService();
        var sessionId = await service.CreateAsync("user-a");
        await service.AppendAsync(
            "user-a",
            sessionId,
            [new ChatMessage(ChatRole.User, "Original message")]);

        Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await service.AppendAsync(
                "user-b",
                sessionId,
                [new ChatMessage(ChatRole.User, "Injected message")]));
        var restored = await service.ReadAsync("user-a", sessionId);

        Assert.Multiple(() =>
        {
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored, Has.Count.EqualTo(1));
            Assert.That(restored![0].Text, Is.EqualTo("Original message"));
        });
    }

    [Test]
    public async Task ReadAsync_UnknownSession_ReturnsNoHistory()
    {
        var service = CreateService();

        var restored = await service.ReadAsync("user-a", "missing-session");

        Assert.That(restored, Is.Null);
    }

    [Test]
    public void PersistentStorageEnabled_InMemoryStore_ReturnsFalse()
    {
        var service = CreateService();

        Assert.That(service.PersistentStorageEnabled, Is.False);
    }

    [Test]
    public async Task UpdateTitleAsync_OwnedPersistentSession_TrimsAndSavesTitle()
    {
        var store = Substitute.For<IChatHistoryStore>();
        store.IsPersistent.Returns(true);
        var originalUpdatedAt = new DateTime(2026, 10, 1, 8, 30, 0, DateTimeKind.Utc);
        var session = new ChatHistorySessionState
        {
            SessionId = "session-42",
            UserId = "user-a",
            Title = "Generated title",
            CreatedAt = originalUpdatedAt,
            UpdatedAt = originalUpdatedAt
        };
        store.GetAsync("user-a", "session-42", Arg.Any<CancellationToken>())
            .Returns(session);
        var service = new ChatHistoryService(store);

        var updated = await service.UpdateTitleAsync(
            "user-a",
            "session-42",
            "  My debt overview  ");

        Assert.That(updated, Is.True);
        await store.Received(1).SaveAsync(
            Arg.Is<ChatHistorySessionState>(saved =>
                saved.SessionId == "session-42" &&
                saved.UserId == "user-a" &&
                saved.Title == "My debt overview" &&
                saved.UpdatedAt > originalUpdatedAt),
            Arg.Any<CancellationToken>());
    }

    [TestCase("")]
    [TestCase("   ")]
    public void UpdateTitleAsync_InvalidTitle_RejectsUpdateWithoutReadingStore(string title)
    {
        var store = Substitute.For<IChatHistoryStore>();
        store.IsPersistent.Returns(true);
        var service = new ChatHistoryService(store);

        var exception = Assert.ThrowsAsync<ArgumentException>(async () =>
            await service.UpdateTitleAsync("user-a", "session-42", title));

        Assert.That(
            exception!.Message,
            Does.StartWith("Enter a chat title between 1 and 70 characters."));
        _ = store.DidNotReceiveWithAnyArgs().GetAsync(default!, default!, default);
        _ = store.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
    }

    [Test]
    public void UpdateTitleAsync_TitleExceedsMaximumLength_RejectsUpdateWithoutReadingStore()
    {
        var store = Substitute.For<IChatHistoryStore>();
        store.IsPersistent.Returns(true);
        var service = new ChatHistoryService(store);

        var exception = Assert.ThrowsAsync<ArgumentException>(async () =>
            await service.UpdateTitleAsync(
                "user-a",
                "session-42",
                new string('A', 71)));

        Assert.That(
            exception!.Message,
            Does.StartWith("Enter a chat title between 1 and 70 characters."));
        _ = store.DidNotReceiveWithAnyArgs().GetAsync(default!, default!, default);
        _ = store.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
    }

    [Test]
    public async Task UpdateTitleAsync_UnknownPersistentSession_ReturnsFalseWithoutSaving()
    {
        var store = Substitute.For<IChatHistoryStore>();
        store.IsPersistent.Returns(true);
        store.GetAsync("user-a", "missing-session", Arg.Any<CancellationToken>())
            .Returns((ChatHistorySessionState?)null);
        var service = new ChatHistoryService(store);

        var updated = await service.UpdateTitleAsync(
            "user-a",
            "missing-session",
            "A useful title");

        Assert.That(updated, Is.False);
        _ = store.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
    }

    [TestCase(false, typeof(InMemoryChatHistoryStore), ServiceLifetime.Singleton)]
    [TestCase(true, typeof(DatabaseChatHistoryStore), ServiceLifetime.Scoped)]
    public void AddAgents_PersistenceConfiguration_RegistersExpectedStore(
        bool persistentStorageEnabled,
        Type expectedStoreType,
        ServiceLifetime expectedLifetime)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ChatHistory:PersistentStorageEnabled"] =
                    persistentStorageEnabled.ToString(),
                ["ChatHistory:CleanupInterval"] = "01:00:00",
                ["ExternalResearch:Market"] = "South Africa",
                ["ExternalResearch:CurrencyCode"] = "ZAR"
            })
            .Build();
        var services = new ServiceCollection();

        services.AddAgents(configuration);

        var descriptor = services.Single(service =>
            service.ServiceType == typeof(IChatHistoryStore));
        Assert.Multiple(() =>
        {
            Assert.That(descriptor.ImplementationType, Is.EqualTo(expectedStoreType));
            Assert.That(descriptor.Lifetime, Is.EqualTo(expectedLifetime));
        });
    }

    [Test]
    public void AddAgents_MissingPersistentStorageSetting_RejectsConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ChatHistory:CleanupInterval"] = "01:00:00"
            })
            .Build();
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            services.AddAgents(configuration));

        Assert.That(
            exception!.Message,
            Is.EqualTo("ChatHistory:PersistentStorageEnabled must be configured."));
    }

    [Test]
    public void AddAgents_MissingCleanupInterval_RejectsConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ChatHistory:PersistentStorageEnabled"] = "false"
            })
            .Build();
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            services.AddAgents(configuration));

        Assert.That(
            exception!.Message,
            Is.EqualTo("ChatHistory:CleanupInterval must be configured."));
    }

    [TestCase("00:00:00")]
    [TestCase("-00:00:01")]
    public void AddAgents_NonPositiveCleanupInterval_RejectsConfiguration(
        string cleanupInterval)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ChatHistory:PersistentStorageEnabled"] = "false",
                ["ChatHistory:CleanupInterval"] = cleanupInterval
            })
            .Build();
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            services.AddAgents(configuration));

        Assert.That(
            exception!.Message,
            Is.EqualTo("ChatHistory:CleanupInterval must be greater than zero."));
    }

    private static ChatHistoryService CreateService()
    {
        return new ChatHistoryService(new InMemoryChatHistoryStore());
    }
}
