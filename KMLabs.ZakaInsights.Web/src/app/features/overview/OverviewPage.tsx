import { api } from "../../api/apiClient";
import type { Account, Budget, BudgetItem, LoanOverview, SavingsGoal, TransactionQueryResult, TransactionSummary } from "../../api/types";
import { ErrorNotice } from "../../shared/ErrorNotice";
import { LoadingView } from "../../shared/LoadingView";
import { money } from "../../shared/format";
import { useApiData } from "../../shared/useApiData";

interface OverviewData {
  accounts: Account[];
  budgets: Budget[];
  goals: SavingsGoal[];
  items: BudgetItem[];
  loans: LoanOverview;
  summaries: TransactionSummary[];
}

const isoDate = (value: Date) => {
  const year = value.getFullYear();
  const month = String(value.getMonth() + 1).padStart(2, "0");
  const day = String(value.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
};

export function OverviewPage() {
  const { data, error, loading } = useApiData<OverviewData>(async (signal) => {
    const [budgets, goals, loans, accounts] = await Promise.all([
      api.get<Budget[]>("/api/budgets", signal),
      api.get<SavingsGoal[]>("/api/savings/goals", signal),
      api.get<LoanOverview>("/api/loans", signal),
      api.get<Account[]>("/api/financial-data/accounts", signal),
    ]);
    const today = new Date();
    const currentDate = isoDate(today);
    const current = budgets.find((budget) =>
      budget.periodStartDate.slice(0, 10) <= currentDate && budget.periodEndDate.slice(0, 10) >= currentDate);
    const items = current
      ? await api.get<BudgetItem[]>(`/api/budgets/items?budgetMonth=${current.month.slice(0, 10)}`, signal)
      : [];
    const providers = [...new Set(accounts.map((account) => account.provider))];
    const fromDate = new Date(today.getFullYear(), today.getMonth(), 1);
    const toDate = new Date(today.getFullYear(), today.getMonth() + 1, 0);
    const result = providers.length
      ? await api.post<TransactionQueryResult>("/api/financial-data/transactions/query", {
          queries: providers.map((provider) => ({
            provider,
            filter: {
              accountNumbers: accounts.filter((account) => account.provider === provider).map((account) => account.accountNumber),
              fromDate: isoDate(fromDate),
              toDate: isoDate(toDate),
              sort: { sortBy: 1, direction: 2 },
            },
          })),
        }, signal)
      : { transactions: [], summaries: [] };
    return { accounts, budgets, goals, items, loans, transactions: result.transactions, summaries: result.summaries };
  });

  if (loading) return <LoadingView label="Loading insights..." />;
  if (error || !data) return <ErrorNotice message={error || "Your overview is unavailable."} />;

  const today = new Date();
  const currentDate = isoDate(today);
  const currentBudget = data.budgets.find((budget) =>
    budget.periodStartDate.slice(0, 10) <= currentDate && budget.periodEndDate.slice(0, 10) >= currentDate);
  const balanceFor = (account: Account) => account.currentBalance ?? account.availableBalance ?? 0;
  const cash = data.accounts.filter((account) => account.kind === 1).reduce((total, account) => total + balanceFor(account), 0);
  const savings = data.accounts.filter((account) => account.kind === 3).reduce((total, account) => total + balanceFor(account), 0);
  const debt = data.loans.totalDebt;
  const netWorth = cash + savings - debt;
  const summaryTotal = (name: string) => data.summaries.find((summary) => summary.name === name)?.total ?? 0;
  const moneyIn = summaryTotal("Money in");
  const moneyOut = summaryTotal("Money out");
  const remaining = summaryTotal("Net movement");
  const hasOverspentItem = data.items.some((item) => item.remainingAmount < 0);
  const activeSavingsGoals = data.goals.filter((goal) => goal.status.toLowerCase() === "in progress").length;
  const budgetStatus = !currentBudget ? "No active budget" : hasOverspentItem ? "Needs attention" : "On track";
  const savingsStatus = activeSavingsGoals > 0 ? "In progress" : savings > 0 ? "Available" : "No active goals";
  const spendingStatus = moneyIn <= 0 ? "No activity" : moneyOut <= moneyIn ? "Within income" : "Above income";
  const cashflowSummary = moneyIn <= 0 && moneyOut <= 0
    ? "No cash-flow activity has been recorded this month."
    : remaining < 0 ? "Money out is higher than money in this month." : "Money in is covering this month's outgoings.";

  return (
    <section className="insights-page">
      <div className="insights-header">
        <div className="reference-copy insights-copy">
          <p className="section-kicker">Overview</p>
          <h1>Overview</h1>
          <p>Your finances at a glance.</p>
        </div>
      </div>

      {!data.accounts.length && <div className="app-alert info">Import a statement to see account insights here.</div>}

      <section className="insights-workspace-grid financial-overview-workspace">
        <div className="insights-overview-shell">
          <div className="financial-overview">
            <div className="overview-key-metrics">
              <article><span>Available cash</span><strong>{money(cash)}</strong><small>In transactional accounts</small></article>
              <article><span>Savings</span><strong>{money(savings)}</strong><small>Current savings balance</small></article>
              <article><span>Debt</span><strong>{money(debt)}</strong><small>Total outstanding</small></article>
              <article className={`net-worth-metric ${netWorth < 0 ? "negative" : "positive"}`}><span>Net worth</span><strong>{money(netWorth)}</strong><small>Cash and savings, less debt</small></article>
            </div>

            <section className="monthly-cashflow-card">
              <div className="overview-card-heading">
                <div><h2>This month</h2><p>{today.toLocaleDateString(undefined, { month: "long", year: "numeric" })} activity</p></div>
                <strong className={`cashflow-result ${remaining < 0 ? "negative" : "positive"}`}>{money(remaining)}</strong>
              </div>
              <div className="monthly-cashflow-values">
                <div><span>Money in</span><strong>{money(moneyIn)}</strong></div>
                <div><span>Money out</span><strong>{money(moneyOut)}</strong></div>
                <div><span>Net cash flow</span><strong className={remaining < 0 ? "negative" : "positive"}>{money(remaining)}</strong></div>
              </div>
              <p className={`cashflow-summary ${remaining < 0 ? "negative" : "positive"}`}>{cashflowSummary}</p>
            </section>

            <section className="financial-health-card">
              <div className="overview-card-heading"><div><h2>Current status</h2><p>The areas that shape your position</p></div></div>
              <div className="financial-health-list">
                <div><span className={`financial-health-dot ${!currentBudget ? "neutral" : hasOverspentItem ? "caution" : "healthy"}`} /><span>Budget plan</span><strong>{budgetStatus}</strong></div>
                <div><span className={`financial-health-dot ${activeSavingsGoals > 0 || savings > 0 ? "healthy" : "neutral"}`} /><span>Savings plan</span><strong>{savingsStatus}</strong></div>
                <div><span className={`financial-health-dot ${debt > 0 ? "caution" : "healthy"}`} /><span>Debt</span><strong>{debt > 0 ? "Outstanding" : "Clear"}</strong></div>
                <div><span className={`financial-health-dot ${moneyIn <= 0 ? "neutral" : moneyOut <= moneyIn ? "healthy" : "caution"}`} /><span>Cash flow</span><strong>{spendingStatus}</strong></div>
              </div>
            </section>
          </div>
        </div>
      </section>
    </section>
  );
}
