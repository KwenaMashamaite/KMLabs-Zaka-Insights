namespace KMLabs.ZakaInsights.Application.Models
{
    /// <summary>
    /// Contains the application-configured fallback schedule used when a user has not saved an override.
    /// </summary>
    /// <param name="DayOfMonth">The recurring calendar day on which delivery becomes due.</param>
    /// <param name="RunAt">The local time at which delivery becomes due.</param>
    /// <param name="TimeZone">The time zone used to evaluate the configured schedule.</param>
    public sealed record BudgetDocumentDeliveryDefaults(
        int DayOfMonth,
        TimeOnly RunAt,
        TimeZoneInfo TimeZone);
}
