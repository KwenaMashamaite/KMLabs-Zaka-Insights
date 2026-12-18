import type { Budget } from './Budget';
import type { BudgetItem } from './BudgetItem';
import type { BudgetPeriodOption } from './BudgetPeriodOption';

export interface BudgetWorkspaceLoad {
  budgets: BudgetPeriodOption[];
  budget: Budget | null;
  items: BudgetItem[];
}
