using Microsoft.Extensions.AI;
using System.Text.RegularExpressions;

namespace KMLabs.ZakaInsights.Agents.Clients;

/// <summary>Builds a transient retry request when the provider specifically identifies a historical image.</summary>
public static partial class FinancialChatHistoryMediaFallback
{
    /// <summary>
    /// Tries to remove image media from older messages, keeping the active user message and original history intact.
    /// </summary>
    /// <param name="messages">The original provider request messages.</param>
    /// <param name="activeIndex">The index of the verified, current user message.</param>
    /// <param name="code">The provider's structured error code, not its error message.</param>
    /// <param name="parameter">The provider's structured path to the failing image content.</param>
    /// <returns>A temporary retry request, or null when the error does not establish safe historical scope.</returns>
    public static IReadOnlyList<ChatMessage>? TryCreate(
        IReadOnlyList<ChatMessage> messages,
        int activeIndex,
        string? code,
        string? parameter)
    {
        if (activeIndex <= 0 || activeIndex >= messages.Count || parameter is null || parameter.Length > 100 ||
            code is not ("invalid_image" or "invalid_image_url" or "invalid_image_format" or
                "image_parse_error" or "unsupported_image" or "image_too_large"))
        {
            return null;
        }

        var match = HistoricalImagePath().Match(parameter);
        if (!match.Success ||
            !int.TryParse(match.Groups[1].Value, out var messageIndex) ||
            !int.TryParse(match.Groups[2].Value, out var contentIndex) ||
            messageIndex >= activeIndex ||
            contentIndex >= messages[messageIndex].Contents.Count ||
            !IsChatImage(messages[messageIndex], messages[messageIndex].Contents[contentIndex]))
        {
            return null;
        }

        var retry = messages.ToArray();
        for (var index = 0; index < activeIndex; index++)
        {
            var original = retry[index];
            var kept = original.Contents.Where(content => !IsChatImage(original, content)).ToList();
            if (kept.Count == original.Contents.Count)
            {
                continue;
            }

            if (kept.Count == 0)
            {
                kept.Add(new TextContent("[An earlier image is not available for this reply.]"));
            }

            retry[index] = new ChatMessage(original.Role, kept)
            {
                AuthorName = original.AuthorName,
                MessageId = original.MessageId
            };
        }

        return retry;
    }

    private static bool IsChatImage(ChatMessage message, AIContent content)
    {
        if (message.Role != ChatRole.User && message.Role != ChatRole.Assistant)
        {
            return false;
        }

        return content switch
        {
            DataContent data => data.MediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase),
            UriContent uri => uri.MediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    [GeneratedRegex(@"\Amessages\[([0-9]{1,8})\]\.content\[([0-9]{1,8})\](?:\.image_url(?:\.url)?)?\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex HistoricalImagePath();
}
