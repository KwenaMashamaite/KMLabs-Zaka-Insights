import type { Budget } from '../models/Budget';
import type { BudgetItem } from '../models/BudgetItem';

export type SpendView = 'budgeted' | 'actual' | 'expectations';

export function isUnallocated(item: BudgetItem): boolean {
  return item.isSystemGenerated && item.name.toLowerCase().includes('unallocated');
}

export function isOtherIncome(item: BudgetItem): boolean {
  return item.isSystemGenerated && item.name.toLowerCase().includes('income');
}

export function budgetAmounts(budget: Budget, items: BudgetItem[]) {
  const budgeted = Math.max(0, budget.amount - budget.availableAmount);
  const unallocated = items.find(isUnallocated)?.spentAmount ?? 0;
  const remaining = Math.max(0, budget.amount - budgeted - unallocated);
  return { budgeted, unallocated, remaining };
}

function budgetListRank(item: BudgetItem): number {
  if (!item.isSystemGenerated) return 0;
  return isUnallocated(item) ? 2 : 1;
}

export function filterBudgetItems(items: BudgetItem[], search: string): BudgetItem[] {
  const query = search.trim().toLowerCase();
  return items.filter((item) => !item.isComponent &&
    (!query || `${item.name} ${item.isRecurring ? 'recurring' : ''} ${item.isSystemGenerated ? 'system' : ''}`
      .toLowerCase().includes(query)))
    .sort((left, right) => budgetListRank(left) - budgetListRank(right));
}

export function budgetSpendRows(items: BudgetItem[], mode: SpendView, remaining: number) {
  const rows = items.filter((item) => !isOtherIncome(item)).map((item) => ({
    key: String(item.id),
    name: item.name,
    amount: mode === 'budgeted' && !item.isSystemGenerated ? item.amount : item.spentAmount,
    target: !item.isSystemGenerated && item.amount > 0 ? item.amount : null,
  })).filter((entry) => entry.amount > 0 || (mode === 'expectations' && entry.target !== null));

  if (mode === 'budgeted' && remaining > 0 && rows.length > 0) {
    rows.push({ key: 'remaining', name: 'Remaining salary', amount: remaining, target: null });
  }

  return rows.sort((left, right) => right.amount - left.amount || left.name.localeCompare(right.name));
}
