namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>
/// Identifies the supported public-information subjects that may provide context for a user's finances.
/// </summary>
public enum ExternalResearchTopic
{
    /// <summary>Salary, total-cost-to-company, and compensation benchmarks.</summary>
    SalaryBenchmark,

    /// <summary>Public cost-of-living benchmarks for a specified market.</summary>
    CostOfLiving,

    /// <summary>Employment demand, role availability, and workforce trends.</summary>
    EmploymentMarket,

    /// <summary>Inflation, earnings growth, and other official economic indicators.</summary>
    EconomicIndicator,

    /// <summary>Published interest rates, exchange rates, and comparable financial rates.</summary>
    FinancialRate,

    /// <summary>Current financial regulations and official regulatory guidance.</summary>
    Regulation
}
