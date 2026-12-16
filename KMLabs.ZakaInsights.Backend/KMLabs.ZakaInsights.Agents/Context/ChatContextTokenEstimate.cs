using Microsoft.Extensions.AI;
using System.Text;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Context;

/// <summary>Estimates a conservative context cost without resolving or logging attachments.</summary>
internal static class ChatContextTokenEstimate
{
    /// <summary>Estimates the cost of the supplied messages and their role framing.</summary>
    /// <param name="messages">The messages to measure.</param>
    /// <param name="mediaCost">The host's conservative reserve per media attachment.</param>
    /// <returns>An estimated upper budget charge for the recognized payload.</returns>
    public static long ForMessages(IEnumerable<ChatMessage> messages, int mediaCost)
    {
        var total = 0L;
        foreach (var message in messages)
        {
            total += 12 + Encoding.UTF8.GetByteCount(message.AuthorName ?? string.Empty);
            foreach (var content in message.Contents)
            {
                total += 8 + Estimate(content, mediaCost);
            }
        }

        return total;
    }

    private static long Estimate(AIContent content, int mediaCost)
    {
        switch (content)
        {
            case TextContent text:
                return Encoding.UTF8.GetByteCount(text.Text ?? string.Empty);
            case DataContent:
            case UriContent:
                return mediaCost;
        }

        try
        {
            return JsonSerializer.SerializeToUtf8Bytes(content, JsonSerializerOptions.Web).LongLength;
        }
        catch (NotSupportedException)
        {
            return int.MaxValue;
        }
    }
}
