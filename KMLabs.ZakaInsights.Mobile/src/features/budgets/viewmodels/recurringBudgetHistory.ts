import type { BudgetItem } from '../models/BudgetItem';

type RecurringIdentity = Pick<BudgetItem, 'isRecurring' | 'isComponent' | 'name' | 'parentBudgetItemName'>;

export function recurringBudgetHistory(items: BudgetItem[], selected: RecurringIdentity) {
  const byMonth = new Map<string, { month: string; spent: number; budgeted: number; items: BudgetItem[] }>();
  const plain = (name?: string | null) => name?.trim().toLowerCase() ?? '';
  if (selected.isRecurring) for (const item of items) {
    const month = item.budgetMonth?.slice(0, 7);
    if (!month || !/^\d{4}-(0[1-9]|1[0-2])$/.test(month) || !item.isRecurring || item.isComponent !== selected.isComponent
      || plain(item.name) !== plain(selected.name) || plain(item.parentBudgetItemName) !== plain(selected.parentBudgetItemName)) continue;
    const row = byMonth.get(month) ?? { month, spent: 0, budgeted: 0, items: [] };
    if (row.items.some(({ id, budgetId }) => id === item.id && budgetId === item.budgetId)) continue;
    row.spent += Math.round(item.spentAmount * 100);
    row.budgeted += Math.round(item.amount * 100);
    row.items.push(item);
    byMonth.set(month, row);
  }
  return [...byMonth.values()].sort((a, b) => b.month.localeCompare(a.month))
    .map((row) => ({ ...row, spent: row.spent / 100, budgeted: row.budgeted / 100 }));
}

export type SpendingHistoryRow = ReturnType<typeof recurringBudgetHistory>[number];
export type SpendingHistoryChart = 'bars' | 'trend' | 'comparison';

const minor = (amount: number) => Math.round(amount * 100);

export function budgetItemSpendingHistory(items: BudgetItem[], selected: BudgetItem, selectedMonth: string) {
  // History contains earlier budgets, not the budget the user is currently viewing.
  const rows = recurringBudgetHistory(items, selected).filter(({ month }) => month < selectedMonth.slice(0, 7));
  const chronological = [...rows].reverse();
  const spent = rows.reduce((sum, row) => sum + minor(row.spent), 0);
  const budgeted = rows.reduce((sum, row) => sum + minor(row.budgeted), 0);
  const previous = rows[1];
  const latest = rows[0];
  const change = previous && latest ? minor(latest.spent) - minor(previous.spent) : 0;
  const peak = rows.reduce<SpendingHistoryRow | undefined>(
    (highest, row) => !highest || row.spent > highest.spent ? row : highest, undefined,
  );

  return {
    rows, chronological,
    totalSpent: spent / 100,
    averageSpent: rows.length ? Math.round(spent / rows.length) / 100 : 0,
    variance: (spent - budgeted) / 100,
    peak: peak && spent > 0 && rows.every(row => row.spent >= 0)
      ? { month: peak.month, share: minor(peak.spent) * 100 / spent } : undefined,
    trend: previous && latest ? {
      previous: previous.month, latest: latest.month, change: change / 100,
      percent: previous.spent > 0 ? Math.abs(change) * 100 / minor(previous.spent) : undefined,
    } : undefined,
  };
}

export function historyBudgetVariance(row: Pick<SpendingHistoryRow, 'spent' | 'budgeted'>) {
  return (minor(row.spent) - minor(row.budgeted)) / 100;
}
