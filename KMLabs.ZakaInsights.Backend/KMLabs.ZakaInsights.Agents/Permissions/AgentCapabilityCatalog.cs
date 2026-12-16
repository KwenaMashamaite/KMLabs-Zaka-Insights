using System.Collections.Frozen;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Agents.Tools;

namespace KMLabs.ZakaInsights.Agents.Permissions;

/// <summary>Lists supported Financial Chat operations and the user-facing control hierarchy.</summary>
public sealed class AgentCapabilityCatalog
{
    private static readonly FrozenDictionary<string, AgentToolPermissionOperation> DefaultEntries = new AgentToolPermissionOperation[]
    {
        new("accounts/credit/utilization", "accounts", "Accounts", "accounts/credit", "Credit utilization", "Credit utilization and targets", false),
        new("accounts/portfolio/list", "accounts", "Accounts", "accounts/portfolio", "Portfolio", "Imported accounts and balances", false),
        new("benefits/petrol-card/read", "benefits", "Benefits", "benefits/petrol-card", "Petrol card", "Petrol card benefits", false),
        new("budgets/items/compare", "budgets", "Budgets", "budgets/items", "Budget items", "Item spending across periods", false),
        new("budgets/items/transactions", "budgets", "Budgets", "budgets/items", "Budget items", "Transactions that contribute to a budget item", false),
        new("budgets/items/view", "budgets", "Budgets", "budgets/items", "Budget items", "Budget items and rules", false),
        new("budgets/periods/income", "budgets", "Budgets", "budgets/periods", "Periods and totals", "Payslip-backed budget proposal", false),
        new("budgets/periods/list", "budgets", "Budgets", "budgets/periods", "Periods and totals", "Budget periods", false),
        new("budgets/periods/view", "budgets", "Budgets", "budgets/periods", "Periods and totals", "Budget totals", false),
        new("loans/balances/cards", "loans", "Loans and credit", "loans/balances", "Debt and cards", "Credit card amounts and limits", false),
        new("loans/balances/overview", "loans", "Loans and credit", "loans/balances", "Debt and cards", "Loan and debt overview", false),
        new("reports/budget/summary", "reports", "Reports", "reports/budget", "Budget reports", "Budget reports and comparisons", false),
        new("salary/payslips/list", "salary", "Salary", "salary/payslips", "Payslips", "List and search payslips", false),
        new("salary/payslips/view", "salary", "Salary", "salary/payslips", "Payslips", "Monthly payslip details", false),
        new("savings/accounts/list", "savings", "Savings", "savings/accounts", "Savings accounts", "Savings accounts and balances", false),
        new("savings/goals/history", "savings", "Savings", "savings/goals", "Goals and targets", "Historical savings goal balances", false),
        new("savings/goals/targets", "savings", "Savings", "savings/goals", "Goals and targets", "Savings targets and progress", false),
        new("savings/goals/view", "savings", "Savings", "savings/goals", "Goals and targets", "Savings goals and allocations", false),
        new("savings/movement/contributions", "savings", "Savings", "savings/movement", "Contributions and movements", "Savings contributions", false),
        new("savings/movement/transactions", "savings", "Savings", "savings/movement", "Contributions and movements", "Savings transactions and fees", false),
        new("transactions/activity/list", "transactions", "Transactions", "transactions/activity", "Activity", "Imported transactions", false),
        new("transactions/activity/summaries", "transactions", "Transactions", "transactions/activity", "Activity", "Transaction summaries", false),
        new("transactions/categories/custom", "transactions", "Transactions", "transactions/categories", "Categories", "Custom categories", false),
        new("transactions/categories/rules", "transactions", "Transactions", "transactions/categories", "Categories", "Effective category rules", false),
        new("transactions/categories/transactions", "transactions", "Transactions", "transactions/categories", "Categories", "Transactions assigned to a category", false),
        new("transactions/categories/view", "transactions", "Transactions", "transactions/categories", "Categories", "Category hierarchy and rules", false),
        new("transactions/rules/names", "transactions", "Transactions", "transactions/rules", "Rules", "Transaction naming rules", false),
        new("transactions/rules/override", "transactions", "Transactions", "transactions/rules", "Rules", "Category override rules", false),
        new("transactions/rules/override-history", "transactions", "Transactions", "transactions/rules", "Rules", "Transaction override history", false),
        new("transactions/rules/system-transfers", "transactions", "Transactions", "transactions/rules", "Rules", "System transfer rules", false),
        new("transactions/rules/transfers", "transactions", "Transactions", "transactions/rules", "Rules", "Custom transfer rules", false),
    }.ToFrozenDictionary(operation => operation.Key, StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, string[]> DefaultRequired = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["budgets/items/compare"] = ["transactions/activity/summaries"],
        ["budgets/periods/income"] = ["salary/payslips/list", "salary/payslips/view"],
        ["budgets/items/transactions"] = ["transactions/activity/list"],
        ["transactions/categories/view"] = ["transactions/categories/rules"],
        ["transactions/categories/transactions"] = ["transactions/activity/list", "transactions/activity/summaries"],
        ["loans/balances/overview"] = ["loans/balances/cards", "accounts/credit/utilization"],
        ["loans/balances/cards"] = ["accounts/credit/utilization"],
        ["reports/budget/summary"] = ["budgets/periods/view", "budgets/items/view", "transactions/activity/summaries", "salary/payslips/view"],
        ["savings/accounts/list"] = ["accounts/portfolio/list"],
        ["savings/movement/contributions"] = ["transactions/activity/list"],
        ["savings/movement/transactions"] = ["transactions/activity/list"],
        ["savings/goals/history"] = ["savings/goals/view"],
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private readonly FrozenDictionary<string, AgentToolPermissionOperation> _entries;
    private readonly FrozenDictionary<string, string[]> _required;

    /// <summary>Creates the production catalog with the Financial Chat tools registered today.</summary>
    public AgentCapabilityCatalog()
    {
        _entries = DefaultEntries;
        _required = DefaultRequired;
    }

    /// <summary>Creates a catalog from explicit operations and secondary requirements.</summary>
    /// <param name="operations">The supported operations, each with its exact kind.</param>
    /// <param name="requirements">Optional per-operation secondary keys.</param>
    public AgentCapabilityCatalog(IEnumerable<AgentToolPermissionOperation> operations,
        IReadOnlyDictionary<string, string[]>? requirements = null)
    {
        _entries = operations.ToFrozenDictionary(operation => operation.Key, StringComparer.Ordinal);
        _required = (requirements ?? new Dictionary<string, string[]>())
            .ToFrozenDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal);
    }

    /// <summary>Gets the exact supported kind for an operation or null when unregistered or invalid.</summary>
    /// <param name="key">One catalog operation key.</param>
    /// <returns>The authorized kind registered in the catalog, never inferred from function metadata.</returns>
    public AgentToolKind? GetKind(string key)
    {
        if (!_entries.TryGetValue(key, out var operation))
        {
            return null;
        }

        return operation.Kind switch
        {
            "read" => AgentToolKind.Read,
            "create" => AgentToolKind.Create,
            "update" => AgentToolKind.Update,
            "delete" => AgentToolKind.Delete,
            _ => null
        };
    }

    /// <summary>Gets the stable secondary permissions required by a supported catalog operation.</summary>
    /// <param name="key">An operation key.</param>
    /// <returns>Secondary keys or an empty sequence.</returns>
    public IEnumerable<string> GetRequirements(string key)
    {
        return _required.TryGetValue(key, out var dependencies) ? dependencies.Select(value => value) : [];
    }

    /// <summary>Gets the registered supported operations by their stable key.</summary>
    public IReadOnlyDictionary<string, AgentToolPermissionOperation> Operations => _entries;
}
