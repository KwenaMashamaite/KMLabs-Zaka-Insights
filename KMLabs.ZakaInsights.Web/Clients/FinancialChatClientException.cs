namespace KMLabs.ZakaInsights.Web.Clients;

/// <summary>A sanitized Financial Chat failure with an optional validated support reference.</summary>
internal sealed class FinancialChatClientException(string message) : InvalidOperationException(message)
{
}
