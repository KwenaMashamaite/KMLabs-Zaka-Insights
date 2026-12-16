using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Context;

/// <summary>Keeps the most recent complete exchanges that fit the estimated context budget.</summary>
public sealed class SlidingWindowChatContextStrategy : IChatContextStrategy
{
    /// <summary>Gets the stable key for the recent-message context strategy.</summary>
    public const string StrategyKey = "sliding-window";

    /// <inheritdoc />
    public ChatContextStrategyOption Option { get; } = new(
        StrategyKey, "Recent-message window", "Use the most recent complete turns that fit. Saved conversations stay intact.");

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<ChatMessage>> SelectAsync(ChatContextSelection selection, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var messages = selection.History;
        var budget = selection.HistoryTokenBudget;
        var start = messages.Count;
        var end = messages.Count;
        for (var index = messages.Count - 1; index >= 0; index--)
        {
            ct.ThrowIfCancellationRequested();
            if (!StartsExchange(messages[index]))
            {
                continue;
            }

            var exchange = messages.Skip(index).Take(end - index).ToArray();
            var cost = ChatContextTokenEstimate.ForMessages(exchange, selection.MediaTokenEstimate);
            if (cost > budget || !IsComplete(exchange))
            {
                break;
            }

            start = index;
            end = index;
            budget -= cost;
        }

        return ValueTask.FromResult<IReadOnlyList<ChatMessage>>(messages.Skip(start).ToArray());
    }

    internal static bool StartsExchange(ChatMessage message)
    {
        return message.Role == ChatRole.User &&
            message.Contents.Any(content => content is TextContent or DataContent or UriContent);
    }

    internal static bool IsComplete(IReadOnlyList<ChatMessage> exchange)
    {
        var calls = new HashSet<string>(StringComparer.Ordinal);
        var hasReply = false;
        foreach (var message in exchange)
        {
            if (message.Role == ChatRole.Assistant && message.Contents.OfType<TextContent>().Any())
            {
                hasReply = true;
            }

            foreach (var content in message.Contents)
            {
                if (content is FunctionCallContent call && !calls.Add(call.CallId))
                {
                    return false;
                }

                if (content is FunctionResultContent result && !calls.Remove(result.CallId))
                {
                    return false;
                }
            }
        }

        return hasReply && calls.Count == 0;
    }
}
