namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Identifies a safe destination available from a structured financial response.
/// </summary>
public enum FinancialChatPage
{
    /// <summary>
    /// Opens the transaction workspace.
    /// </summary>
    Transactions = 0,

    /// <summary>
    /// Opens the budget workspace.
    /// </summary>
    Budgets = 1,

    /// <summary>
    /// Opens the savings workspace.
    /// </summary>
    Savings = 2,

    /// <summary>
    /// Opens the account workspace.
    /// </summary>
    Accounts = 3,

    /// <summary>
    /// Opens the loans workspace.
    /// </summary>
    Loans = 4,

    /// <summary>
    /// Opens the reports workspace.
    /// </summary>
    Reports = 5
}
