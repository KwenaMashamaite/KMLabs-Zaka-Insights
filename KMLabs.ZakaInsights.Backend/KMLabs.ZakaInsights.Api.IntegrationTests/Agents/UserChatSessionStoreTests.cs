using KMLabs.ZakaInsights.Agents.History;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class UserChatSessionStoreTests
{
    [Test]
    public void TryRead_OwnerRequestsSession_ReturnsCompleteHistory()
    {
        var store = new UserChatSessionStore();
        var sessionId = store.Create("user-a");
        ChatMessage[] messages =
        [
            new(ChatRole.User, "How was my spending?"),
            new(ChatRole.Assistant, "Your spending was R1,250.00.")
        ];
        store.Append("user-a", sessionId, messages);

        var found = store.TryRead("user-a", sessionId, out var restored);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(restored, Has.Count.EqualTo(2));
            Assert.That(restored[0].Role, Is.EqualTo(ChatRole.User));
            Assert.That(restored[0].Text, Is.EqualTo("How was my spending?"));
            Assert.That(restored[1].Role, Is.EqualTo(ChatRole.Assistant));
            Assert.That(restored[1].Text, Is.EqualTo("Your spending was R1,250.00."));
        });
    }

    [Test]
    public void TryRead_DifferentUserRequestsSession_RejectsAccess()
    {
        var store = new UserChatSessionStore();
        var sessionId = store.Create("user-a");
        store.Append(
            "user-a",
            sessionId,
            [new ChatMessage(ChatRole.User, "Show my private balances.")]);

        var exception = Assert.Throws<UnauthorizedAccessException>(() =>
            store.TryRead("user-b", sessionId, out _));

        Assert.That(exception!.Message, Is.EqualTo("The chat session is not available for this user."));
    }

    [Test]
    public void Append_DifferentUserTargetsSession_RejectsWriteAndPreservesHistory()
    {
        var store = new UserChatSessionStore();
        var sessionId = store.Create("user-a");
        store.Append(
            "user-a",
            sessionId,
            [new ChatMessage(ChatRole.User, "Original message")]);

        Assert.Throws<UnauthorizedAccessException>(() =>
            store.Append(
                "user-b",
                sessionId,
                [new ChatMessage(ChatRole.User, "Injected message")]));
        var found = store.TryRead("user-a", sessionId, out var restored);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(restored, Has.Count.EqualTo(1));
            Assert.That(restored[0].Text, Is.EqualTo("Original message"));
        });
    }

    [Test]
    public void TryRead_UnknownSession_ReturnsNoHistory()
    {
        var store = new UserChatSessionStore();

        var found = store.TryRead("user-a", "missing-session", out var restored);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.False);
            Assert.That(restored, Is.Empty);
        });
    }
}
