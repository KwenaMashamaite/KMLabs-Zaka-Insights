import { useState } from "react";

import { api } from "../../api/apiClient";
import type { SavingsAccount, SavingsContribution, SavingsGoal } from "../../api/types";
import { Dropdown } from "../../shared/Dropdown";
import { ErrorNotice } from "../../shared/ErrorNotice";
import { LoadingView } from "../../shared/LoadingView";
import { money } from "../../shared/format";
import { useApiData } from "../../shared/useApiData";

type View = "current" | "goals" | "contributions";

export function SavingsPage() {
  const state = useApiData(async (signal) => { const [accounts, goals, contributions] = await Promise.all([api.get<SavingsAccount[]>("/api/savings/accounts", signal), api.get<SavingsGoal[]>("/api/savings/goals", signal), api.get<SavingsContribution[]>("/api/savings/contributions", signal)]); return { accounts, goals, contributions }; });
  const [view, setView] = useState<View>("current");
  const [accountNumber, setAccountNumber] = useState("");
  if (state.loading) return <LoadingView label="Loading savings..." />;
  if (state.error || !state.data) return <ErrorNotice message={state.error || "Savings data is unavailable."} />;
  const accounts = state.data.accounts.filter((item) => !accountNumber || item.accountNumber === accountNumber);
  const goals = state.data.goals.filter((item) => !accountNumber || item.accountNumber === accountNumber);
  const contributions = state.data.contributions.filter((item) => !accountNumber || item.accountNumber === accountNumber);
  const total = accounts.reduce((sum, item) => sum + item.currentBalance, 0);
  return <section className="insights-page savings-page"><div className="insights-header"><div className="reference-copy insights-copy"><p className="section-kicker">Savings</p></div></div><section className="insight-panel savings-workspace"><div className="panel-heading transactions-heading"><h2>{view === "current" ? "Current savings" : view === "goals" ? "Savings goals" : "Savings contributions"}</h2><div className="insights-actions"><Dropdown label="Account" ariaLabel="Savings account" value={accountNumber} options={[{ value: "", label: "All savings accounts" }, ...state.data.accounts.map((item) => ({ value: item.accountNumber, label: item.displayName }))]} onChange={setAccountNumber} /><div className="mud-button-group-root"><button className={view === "current" ? "active-view-button" : ""} onClick={() => setView("current")}>Current savings</button><button className={view === "goals" ? "active-view-button" : ""} onClick={() => setView("goals")}>Goals</button><button className={view === "contributions" ? "active-view-button" : ""} onClick={() => setView("contributions")}>Contributions</button></div></div></div>{view === "current" ? <CurrentSavings accounts={accounts} goals={goals} total={total} /> : view === "goals" ? <GoalsView goals={goals} accountSelected={!!accountNumber} /> : <ContributionsView rows={contributions} />}</section></section>;
}

function CurrentSavings({ accounts, goals, total }: { readonly accounts: SavingsAccount[]; readonly goals: SavingsGoal[]; readonly total: number }) {
  const saved = goals.reduce((sum, item) => sum + item.savedAmount, 0), targets = goals.reduce((sum, item) => sum + item.targetAmount, 0);
  return <><div className="savings-summary-grid"><Metric label="Total savings" value={money(total)} /><Metric label="Savings accounts" value={String(accounts.length)} /><Metric label="Goal progress" value={`${targets ? Math.round(saved / targets * 100) : 0}%`} /><Metric label="Still needed" value={money(Math.max(0, targets - saved))} /></div><div className="savings-current-grid"><section><div className="panel-subheading"><span>Savings accounts</span><strong>{accounts.length} active</strong></div><div className="savings-account-list">{accounts.map((item) => <div key={item.accountNumber}><strong>{item.displayName}</strong><span>{item.accountNumber}</span><small>{item.provider}</small></div>)}</div></section><section><div className="panel-subheading"><span>Allocation</span><strong>{money(total)}</strong></div><div className="savings-allocation-bars">{accounts.map((item) => <div key={item.accountNumber}><span>{item.displayName}</span><i style={{ width: `${total ? item.currentBalance / total * 100 : 0}%` }} /><strong>{money(item.currentBalance)}</strong></div>)}</div></section></div></>;
}

function GoalsView({ goals, accountSelected }: { readonly goals: SavingsGoal[]; readonly accountSelected: boolean }) {
  const [search, setSearch] = useState("");
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const visible = goals.filter((item) => item.name.toLowerCase().includes(search.toLowerCase()));
  const selected = visible.find((item) => item.id === selectedId) ?? visible[0];
  return <div className="transaction-category-layout savings-targets-shell"><aside className="transaction-category-list savings-goals-rail"><div className="panel-subheading"><span>Goals</span><strong>{visible.length} total</strong></div><input type="search" aria-label="Search savings goals" value={search} onChange={(event) => setSearch(event.target.value)} /><button className="savings-create-goal-button" disabled={!accountSelected}>Add goal</button><div className="savings-goal-list">{visible.map((goal) => { const progress = goal.targetAmount ? Math.round(goal.savedAmount / goal.targetAmount * 100) : 0; return <button key={goal.id} className={goal.id === selected?.id ? "selected" : ""} onClick={() => setSelectedId(goal.id)}><strong>{goal.name}</strong><small>{goal.completedAtUtc ? `Completed ${shortDate(goal.completedAtUtc)}` : `From ${shortDate(goal.startDate)} to ${shortDate(goal.targetDate)}`}</small><span>{progress}% complete</span></button>; })}</div></aside><section className="transaction-category-detail savings-goal-detail-panel">{selected && <><div className="savings-goal-detail-header"><h3>{selected.name}</h3><span>{selected.status.toUpperCase()}</span><button>Hide summary</button></div><div className="savings-goal-stats"><Metric label="Opening" value={money(selected.openingBalance)} /><Metric label="Saved" value={money(selected.savedAmount)} /><Metric label="Target" value={money(selected.targetAmount)} /><Metric label="Unplanned" value={money(Math.max(0, selected.targetAmount - selected.savedAmount))} /><Metric label="Ready to assign" value={money(selected.allocationBudget)} /><Metric label="Progress" value={`${selected.targetAmount ? Math.round(selected.savedAmount / selected.targetAmount * 100) : 0}%`} /></div><div className="panel-subheading"><span>Targets</span><button>Add target</button><strong>{selected.targets.length} total</strong></div><div className="savings-target-list">{selected.targets.map((target) => <div key={target.id}><strong>{target.name}</strong><span>{money(target.savedAmount)} / {money(target.targetAmount)}</span><small>{shortDate(target.targetDate)}</small></div>)}</div></>}</section></div>;
}

function ContributionsView({ rows }: { readonly rows: SavingsContribution[] }) {
  const [period, setPeriod] = useState("6");
  const recentStart = new Date();
  recentStart.setMonth(recentStart.getMonth() - Number(period));
  const recent = period === "all" ? rows : rows.filter((item) => new Date(item.date) >= recentStart);
  const months = Object.entries(Object.groupBy(recent, (item) => item.date.slice(0, 7)));
  const periodLabel = period === "all" ? "All time" : `Last ${period} months`;
  return <section className="savings-contributions"><div className="panel-subheading"><span>Contribution history</span><Dropdown label="Period" ariaLabel="Contribution period" value={period} options={[{ value: "6", label: "Last 6 months" }, { value: "12", label: "Last 12 months" }, { value: "all", label: "All time" }]} onChange={setPeriod} /></div><div className="headline-value"><span>Total contributions</span><strong>{money(recent.reduce((sum, item) => sum + item.amount, 0))}</strong><small>{periodLabel}</small></div><div className="savings-contribution-chart">{months.map(([month, items]) => <div key={month}><i style={{ height: `${Math.max(4, (items ?? []).reduce((sum, item) => sum + item.amount, 0) / 40)}px` }} /><span>{new Date(`${month}-01`).toLocaleDateString("en-ZA", { month: "short", year: "numeric" })}</span><strong>{money((items ?? []).reduce((sum, item) => sum + item.amount, 0))}</strong></div>)}</div></section>;
}

function Metric({ label, value }: { readonly label: string; readonly value: string }) { return <div><span>{label}</span><strong>{value}</strong></div>; }
function shortDate(value: string) { const [year, month, day] = value.slice(0, 10).split("-").map(Number); return new Date(year, month - 1, day).toLocaleDateString("en-ZA", { day: "2-digit", month: "short", year: "numeric" }); }
