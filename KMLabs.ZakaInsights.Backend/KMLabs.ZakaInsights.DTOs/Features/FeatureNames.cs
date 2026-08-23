namespace KMLabs.ZakaInsights.DTOs.Features
{
    /// <summary>
    /// Defines the feature names shared by configuration, backend enforcement and client applications.
    /// </summary>
    public static class FeatureNames
    {
        /// <summary>Gets the feature name for reasoning-enhanced budget reports.</summary>
        public const string AdvancedBudgetReports = nameof(AdvancedBudgetReports);

        /// <summary>Gets all feature names that may be exposed to authenticated clients.</summary>
        public static IReadOnlyCollection<string> ClientVisible { get; } =
            Array.AsReadOnly([AdvancedBudgetReports]);
    }
}
