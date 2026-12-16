namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Classifies one attempted read without exposing provider or database details.</summary>
public enum FinancialToolOutcomeCode
{
    /// <summary>The requested records were retrieved.</summary>
    Available,

    /// <summary>The lookup completed and no records matched.</summary>
    NoMatches,

    /// <summary>A required imported source or period is absent.</summary>
    MissingData,

    /// <summary>The selected scope or request input could not be used.</summary>
    InvalidSelection,

    /// <summary>The current account cannot access the requested scope.</summary>
    AccessDenied,

    /// <summary>A dependency could not provide verified data.</summary>
    Unavailable
}
