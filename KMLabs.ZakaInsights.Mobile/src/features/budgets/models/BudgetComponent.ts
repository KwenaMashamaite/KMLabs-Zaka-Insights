export interface BudgetComponent {
  budgetItemId: number;
  name: string;
  amount: number;
  spentAmount: number;
  transactionCount: number;
  isExcluded: boolean;
}
