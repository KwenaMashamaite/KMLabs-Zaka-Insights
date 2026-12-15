import type { Budget } from '../models/Budget';
import type { BudgetItem } from '../models/BudgetItem';

export function canFinalizeBudget(budget: Budget, today = new Date()): boolean {
  const localDate = `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, '0')}-${String(today.getDate()).padStart(2, '0')}`;
  const end = budget.periodEndDate.slice(0, 10);
  return budget.isCommitted && !budget.isFinalized && /^\d{4}-\d{2}-\d{2}$/.test(end) && end < localDate;
}

export function canChangeBudgetItem(budget: Budget, item: BudgetItem): boolean {
  return item.budgetId === budget.id && item.budgetMonth?.slice(0, 7) === budget.month.slice(0, 7) &&
    !budget.isFinalized && !item.isSystemGenerated;
}
