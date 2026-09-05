namespace KMLabs.ZakaInsights.Domain.Settings;

/// <summary>
/// Specifies how many months of savings account balance history are shown in generated reports.
/// </summary>
public enum SavingsContributionPeriod
{
    /// <summary>Includes the month immediately preceding the report month.</summary>
    PreviousMonth,

    /// <summary>Includes the three months immediately preceding the report month.</summary>
    ThreeMonths,

    /// <summary>Includes the six months immediately preceding the report month.</summary>
    SixMonths
}
