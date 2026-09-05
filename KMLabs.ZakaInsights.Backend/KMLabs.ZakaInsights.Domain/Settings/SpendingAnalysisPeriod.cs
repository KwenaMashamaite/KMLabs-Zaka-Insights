namespace KMLabs.ZakaInsights.Domain.Settings;

/// <summary>
/// Specifies how many completed budget periods are compared with the current period in spending analysis reports.
/// </summary>
public enum SpendingAnalysisPeriod
{
    /// <summary>Includes the immediately preceding budget period.</summary>
    PreviousMonth,

    /// <summary>Includes the three immediately preceding budget periods.</summary>
    ThreeMonths,

    /// <summary>Includes the six immediately preceding budget periods.</summary>
    SixMonths
}
