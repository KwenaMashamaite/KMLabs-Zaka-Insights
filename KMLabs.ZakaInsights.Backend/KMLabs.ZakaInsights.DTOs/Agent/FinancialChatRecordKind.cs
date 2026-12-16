namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>Identifies an approved destination type without accepting raw URLs.</summary>
public enum FinancialChatRecordKind
{
    /// <summary>One exact budget period.</summary>
    BudgetPeriod = 1,
    /// <summary>One exact item in a budget period.</summary>
    BudgetItem = 2,
    /// <summary>One imported transaction (or split part) verified by provider, date, and identifier.</summary>
    Transaction = 3,
    /// <summary>One owned savings goal.</summary>
    SavingsGoal = 4,
    /// <summary>One exact target under an owned savings goal.</summary>
    SavingsTarget = 5
}
