using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Answers direct identity questions without invoking model tools.</summary>
public static class FinancialChatIdentityReply
{
    private static readonly HashSet<string> DirectQuestions = new(StringComparer.OrdinalIgnoreCase)
    {
        "who are you", "what are you", "what is your name", "what's your name", "whats your name",
        "what should i call you", "tell me your name", "introduce yourself"
    };

    /// <summary>Returns the canonical reply only for a standalone identity question without attachments.</summary>
    /// <param name="message">The user's current message.</param>
    /// <param name="hasImages">Whether the user has also asked about attached content.</param>
    /// <returns>An identity-only response, or null for normal financial questions.</returns>
    public static FinancialChatResponse? Create(string message, bool hasImages)
    {
        if (hasImages || string.IsNullOrWhiteSpace(message)) return null;

        var words = string.Join(" ", message.Trim().TrimEnd('?', '!', '.').Replace('’', '\'')
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (!DirectQuestions.Contains(words)) return null;

        return new FinancialChatResponse
        {
            Summary = $"I’m {FinancialChatIdentity.Current.DisplayName}, your financial assistant."
        };
    }
}
