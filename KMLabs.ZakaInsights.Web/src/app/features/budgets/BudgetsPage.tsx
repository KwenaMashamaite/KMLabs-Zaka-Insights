import { useMemo, useState } from "react";
import type * as React from "react";

import { api } from "../../api/apiClient";
import type { Budget, BudgetItem, BudgetTransaction } from "../../api/types";
import { ErrorNotice } from "../../shared/ErrorNotice";
import { Dropdown } from "../../shared/Dropdown";
import { LoadingView } from "../../shared/LoadingView";
import { date, money } from "../../shared/format";
import { useApiData } from "../../shared/useApiData";

export function BudgetsPage() {
  const periods = useApiData((signal) => api.get<Budget[]>("/api/budgets", signal));
  const [selectedId, setSelectedId] = useState<number | "">("");
  const [selectedItemId, setSelectedItemId] = useState<number | null>(null);
  const [search, setSearch] = useState("");
  const [view, setView] = useState<"budgets" | "breakdown">("budgets");
  const [detailView, setDetailView] = useState<"transactions" | "daily" | "breakdown" | "history">("transactions");
  const [showCategories, setShowCategories] = useState(true);
  const selected = useMemo(() => periods.data?.find((period) => period.id === selectedId) ?? periods.data?.find((period) => !period.isFinalized) ?? periods.data?.[0], [periods.data, selectedId]);
  const items = useApiData((signal) => selected ? api.get<BudgetItem[]>(`/api/budgets/items?budgetMonth=${selected.month.slice(0, 10)}`, signal) : Promise.resolve([]), [selected?.id]);
  const visibleItems = (items.data ?? []).filter((item) => item.name.toLowerCase().includes(search.trim().toLowerCase()));
  const selectedItem = (items.data ?? []).find((item) => item.id === selectedItemId) ?? visibleItems[0];
  const itemTransactions = useApiData((signal) => selectedItem ? api.get<BudgetTransaction[]>(`/api/budgets/items/${selectedItem.id}/transactions`, signal) : Promise.resolve([]), [selectedItem?.id]);
  const unallocated = (items.data ?? []).find((item) => item.name.toLowerCase().includes("unallocated"));

  if (periods.loading) return <LoadingView label="Loading budgets..." />;
  const error = periods.error || items.error;
  const usedPercent = selected?.amount ? (selected.allocatedAmount / selected.amount) * 100 : 0;
  const remainingPercent = Math.max(0, 100 - usedPercent);
  const periodRange = selected ? `${shortDate(selected.periodStartDate)} - ${shortDate(selected.periodEndDate)}` : "";

  return (
    <section className="insights-page budgets-page">
      <div className="insights-header"><div className="reference-copy insights-copy"><p className="section-kicker">Budgets</p></div></div>
      <div className="insight-panel budgets-workspace">
        <div className="panel-heading transactions-heading">
          <div><h2>Budgets</h2></div>
          <div className="budget-heading-actions">
            <div className="budget-view-tabs"><button className={view === "budgets" ? "active-view-button" : ""} type="button" onClick={() => setView("budgets")}>Budgets</button><button className={view === "breakdown" ? "active-view-button" : ""} type="button" onClick={() => setView("breakdown")}>Breakdown</button></div>
            <button className="app-outline-button" type="button">{selected && !selected.isFinalized ? "Edit budget period" : "Add budget period"}</button>
            {!!periods.data?.length && <div className="budget-month-filter"><Dropdown label="Budget month" ariaLabel="Budget month" value={String(selected?.id ?? "")} options={periods.data.map((period) => ({ value: String(period.id), label: date(period.month, { month: "long", year: "numeric" }) }))} onChange={(value) => setSelectedId(Number(value))} /></div>}
          </div>
        </div>
        {error && <ErrorNotice message={error} />}

        <section className={`budget-period-summary${!selected ? " budget-period-summary-empty" : ""}`}>
          <div className="budget-period-summary-item budget-period-dates"><span className="budget-period-summary-copy"><small>Budget period</small><strong>{selected ? date(selected.month, { month: "short", year: "numeric" }) : "No budget period"}</strong>{selected && <span className="budget-period-range-pill">{periodRange}</span>}</span></div>
          {selected && <div className="budget-period-allocation"><span className="budget-period-summary-copy"><small className="budget-allocation-label">Available &amp; allocation</small><strong className="budget-allocation-available">{money(selected.amount)}</strong><span>available to budget</span><span className="budget-allocation-breakdown"><span className="budget-allocation-breakdown-item budget-allocation-budgeted-stat"><i /><small>Budgeted</small><strong>{money(selected.allocatedAmount)}</strong><em>{usedPercent.toFixed(1)}%</em></span><span className="budget-allocation-breakdown-item budget-allocation-remaining-stat"><i /><small>Remaining</small><strong>{money(selected.availableAmount)}</strong><em>{remainingPercent.toFixed(1)}%</em></span></span></span></div>}
          {selected && <div className="budget-period-summary-item"><span className="budget-period-summary-copy"><small>Unallocated transactions</small><strong>{money(unallocated?.spentAmount ?? 0)}</strong><span>{unallocated?.transactionCount ?? 0} transactions</span></span></div>}
        </section>

        {items.loading ? <LoadingView label="Loading budget items..." /> : view === "breakdown" ? (
          <section className="budget-breakdown-view salary-breakdown-view"><div className="budget-breakdown-toolbar"><div className="budget-breakdown-heading"><span>Budgeted spend</span><strong>{money(selected?.allocatedAmount ?? 0)}</strong></div></div><div className="budget-breakdown-list">{visibleItems.map((item) => <div key={item.id}><span>{item.name}</span><strong>{money(item.amount)}</strong><small>{selected?.amount ? ((item.amount / selected.amount) * 100).toFixed(1) : "0"}% of salary</small></div>)}</div></section>
        ) : (
          <div className="budgets-shell">
            <aside className="budgets-list-panel">
              <div className="panel-subheading"><span>Budget items</span><strong>{visibleItems.length} total</strong></div>
              <label className="list-search-box"><span aria-hidden="true">⌕</span><input type="search" placeholder="Search budget items" value={search} onChange={(event) => setSearch(event.target.value)} /></label>
              {selected?.isFinalized ? <div className="budget-finalized-label">Budget finalized</div> : <div className="budget-list-actions"><button className="savings-create-goal-button" type="button">Add budget item</button></div>}
              {!visibleItems.length ? <div className="budget-empty-state"><strong>{search ? "No budget items found" : "No budget items yet"}</strong><span>{search ? "Try another budget item name." : "No budget items exist for the selected salary month."}</span></div> : <div className="budget-list">{visibleItems.map((item) => <button key={item.id} type="button" className={`budget-card${selectedItem?.id === item.id ? " selected" : ""}`} onClick={() => setSelectedItemId(item.id)}><span className="budget-card-icon" aria-hidden="true">{item.icon || "•"}</span><span className="budget-card-copy"><strong className="budget-card-title">{item.name}</strong><em>{periodRange}</em>{item.isSystemGenerated && <small className="budget-card-meta">System budget item</small>}</span>{item.isRecurring && <small className="budget-recurring-badge">Recurring</small>}</button>)}</div>}
            </aside>
            <section className="budget-detail-panel">
              {!selectedItem ? <div className="savings-empty-panel"><strong>Select a budget item</strong><span>Select an item to view its allocation and spending.</span></div> : <><div className="budget-overview-header"><div className="budget-overview-title"><span className="budget-overview-icon">{selectedItem.icon || "•"}</span><div><h3>{selectedItem.name}</h3><small>{periodRange}</small></div></div></div><div className={`budget-overview${selectedItem.remainingAmount < 0 ? " over-budget" : ""}`}><div className="budget-overview-spend"><span>Spent</span><strong>{money(selectedItem.spentAmount)}</strong><small>of {money(selectedItem.amount)} target</small><div className="budget-overview-progress" style={{ "--budget-progress": `${Math.min(100, selectedItem.amount ? selectedItem.spentAmount / selectedItem.amount * 100 : 0)}%` } as React.CSSProperties}><b /></div><div className="budget-overview-status"><span>{selectedItem.remainingAmount < 0 ? `${money(Math.abs(selectedItem.remainingAmount))} over budget` : "Remaining"}</span>{selectedItem.remainingAmount >= 0 && <strong>{money(selectedItem.remainingAmount)}</strong>}</div><div className="budget-overview-meta"><span>Transactions</span><strong>{selectedItem.transactionCount}</strong><span>Target type</span><strong>{selectedItem.isMinimumAmount ? "Minimum" : "Maximum"}</strong></div></div></div><div className="budget-rule-summary"><div className="panel-subheading"><span>Category</span><button onClick={() => setShowCategories((value) => !value)}>{showCategories ? "Hide" : "Show"}</button><strong>{selectedItem.transactionCategoryId ? 1 : selectedItem.components.length + selectedItem.rules.length}</strong></div>{showCategories && <table className="insights-native-table"><thead><tr><th>Category</th><th>Type</th><th /></tr></thead><tbody>{selectedItem.transactionCategoryName && <tr><td>{selectedItem.transactionCategoryName}</td><td>Included</td><td><button>View</button></td></tr>}{selectedItem.components.map((component) => <tr key={component.budgetItemId}><td>{component.name}</td><td>{component.isExcluded ? "Excluded" : "Included"}</td><td /></tr>)}</tbody></table>}</div><div className="budget-transactions"><div className="panel-subheading"><span>Contributing transactions</span><div className="budget-view-tabs"><button className={detailView === "transactions" ? "active" : ""} onClick={() => setDetailView("transactions")}>Transactions</button><button className={detailView === "daily" ? "active" : ""} onClick={() => setDetailView("daily")}>Daily spend</button><button className={detailView === "breakdown" ? "active" : ""} onClick={() => setDetailView("breakdown")}>Breakdown</button><button className={detailView === "history" ? "active" : ""} onClick={() => setDetailView("history")}>Spend history</button></div><strong>{itemTransactions.data?.length ?? 0}</strong></div>{detailView === "transactions" ? <table className="insights-native-table"><thead><tr><th>Date</th><th>Provider</th><th>Description</th><th>Category</th><th>Amount</th><th>Name</th></tr></thead><tbody>{(itemTransactions.data ?? []).map((transaction, index) => <tr key={`${transaction.provider}-${transaction.date}-${index}`}><td>{shortDate(transaction.date)}</td><td>{transaction.provider}</td><td>{transaction.description}</td><td>{transaction.category}</td><td>{money(transaction.amount)}</td><td>{transaction.name ?? ""}</td></tr>)}</tbody></table> : <div className="category-breakdown-list">{detailView === "daily" ? dailyBreakdown(itemTransactions.data ?? []) : detailView === "breakdown" ? categoryBreakdown(itemTransactions.data ?? []) : <p>Spend history is shown across completed budget periods.</p>}</div>}</div></>}
            </section>
          </div>
        )}
      </div>
    </section>
  );
}

function shortDate(value: string) {
  const [year, month, day] = value.slice(0, 10).split("-").map(Number);
  return new Date(year, month - 1, day).toLocaleDateString("en-ZA", { day: "2-digit", month: "short", year: "numeric" });
}

function dailyBreakdown(rows: BudgetTransaction[]) {
  return Object.entries(Object.groupBy(rows, (row) => shortDate(row.date))).map(([label, group]) => <div key={label}><span>{label}</span><strong>{money((group ?? []).reduce((sum, row) => sum + row.amount, 0))}</strong></div>);
}

function categoryBreakdown(rows: BudgetTransaction[]) {
  return Object.entries(Object.groupBy(rows, (row) => row.category)).map(([label, group]) => <div key={label}><span>{label}</span><strong>{money((group ?? []).reduce((sum, row) => sum + row.amount, 0))}</strong></div>);
}
