export interface BudgetPeriodProposal {
  budgetMonth: string;
  salaryIncome: number;
  hasRecurringBudgetGap?: boolean;
  recurringItems?: RecurringBudgetItemProposal[];
}

export interface RecurringBudgetItemProposal {
  id: number;
  name: string;
  amount: number;
  parentItemId?: number | null;
}
