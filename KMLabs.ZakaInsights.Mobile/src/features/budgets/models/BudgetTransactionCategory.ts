export interface BudgetTransactionCategory {
  id: number;
  name: string;
  icon: string;
  createdAtUtc: string;
  parentCategoryId?: number | null;
  parentCategoryName?: string | null;
}
