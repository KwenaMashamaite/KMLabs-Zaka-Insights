namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>The application-owned identity shown by all Financial Chat clients.</summary>
/// <param name="DisplayName">The approved assistant name, or the product name until one is approved.</param>
public sealed record FinancialChatIdentity(string DisplayName)
{
    /// <summary>The product name used when an assistant name has not been configured.</summary>
    public const string ProductName = "ZakaInsights";
}
