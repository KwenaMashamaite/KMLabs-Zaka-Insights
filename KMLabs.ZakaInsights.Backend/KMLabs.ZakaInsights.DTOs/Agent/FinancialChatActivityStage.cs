namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Identifies safe, user-visible stages of a financial chat run.
/// </summary>
public enum FinancialChatActivityStage
{
    /// <summary>The assistant is processing the message.</summary>
    Working,

    /// <summary>A verified budgets tool has been invoked.</summary>
    CheckingBudgets,

    /// <summary>A verified savings tool has been invoked.</summary>
    CheckingSavings,

    /// <summary>A verified transaction tool has been invoked.</summary>
    CheckingTransactions,

    /// <summary>A verified financial-data tool has been invoked.</summary>
    CheckingFinancialData,

    /// <summary>The final response is being prepared for presentation.</summary>
    PreparingReply
}
