namespace KMLabs.ZakaInsights.DataAccess.Settings.Entities;

/// <summary>The application-wide override for interactive Financial Chat.</summary>
public sealed class FinancialChatProviderSetting
{
    /// <summary>Identifies the one settings row.</summary>
    public int Id { get; set; }
    /// <summary>Gets or sets the supported provider.</summary>
    public string Provider { get; set; } = string.Empty;
    /// <summary>Gets or sets the supported model.</summary>
    public string Model { get; set; } = string.Empty;
    /// <summary>Gets or sets the optional model reasoning level.</summary>
    public string? Reasoning { get; set; }
}
