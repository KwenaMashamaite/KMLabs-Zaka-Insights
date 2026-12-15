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
