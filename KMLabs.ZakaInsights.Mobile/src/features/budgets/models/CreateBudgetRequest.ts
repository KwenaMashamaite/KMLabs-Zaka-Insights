export interface CreateBudgetRequest {
  amount: number;
  payDay: number;
  fromMonth: string;
  toMonth: string;
  confirmed: boolean;
  recurringItems?: RecurringBudgetItemSelection[];
}

export interface RecurringBudgetItemSelection {
  id: number;
  amount: number;
}
