namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>The application-owned identity shown by all Financial Chat clients.</summary>
/// <param name="DisplayName">The approved assistant name, or the product name until one is approved.</param>
public sealed record FinancialChatIdentity(string DisplayName)
{
    /// <summary>Gets the public identity used for new chats and model instructions.</summary>
    public static FinancialChatIdentity Current { get; } = new("ZakaInsights");
}
