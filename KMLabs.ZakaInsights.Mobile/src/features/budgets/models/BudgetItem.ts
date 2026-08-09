import { BudgetComponent } from './BudgetComponent';
import { BudgetRule } from './BudgetRule';

export interface BudgetItem {
  id: number;
  name: string;
  icon: string;
  amount: number;
  isSystemGenerated: boolean;
  isRecurring: boolean;
  isMinimumAmount: boolean;
  isComponent: boolean;
  parentBudgetItemId?: number | null;
  parentBudgetItemName?: string | null;
  parentBudgetItemAmount?: number | null;
  parentBudgetItemSpentAmount?: number | null;
  budgetId?: number | null;
  budgetMonth?: string | null;
  budgetAmount?: number | null;
  budgetAllocatedAmount?: number | null;
  budgetAvailableAmount?: number | null;
  fromDate?: string | null;
  toDate?: string | null;
  spentAmount: number;
  remainingAmount: number;
  transactionCount: number;
  createdAtUtc: string;
  transactionCategoryId?: number | null;
  transactionCategoryName?: string | null;
  rules: BudgetRule[];
  components: BudgetComponent[];
}
