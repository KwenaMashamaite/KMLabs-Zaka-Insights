export interface Budget {
  id: number;
  amount: number;
  payDay: number;
  fromMonth: string;
  toMonth: string;
  isCommitted: boolean;
  isFinalized: boolean;
  month: string;
  periodStartDate: string;
  periodEndDate: string;
  allocatedAmount: number;
  availableAmount: number;
  budgetItemCount: number;
}
