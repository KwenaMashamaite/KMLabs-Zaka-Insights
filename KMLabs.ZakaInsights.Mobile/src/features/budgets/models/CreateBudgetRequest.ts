export interface CreateBudgetRequest {
  amount: number;
  payDay: number;
  fromMonth: string;
  toMonth: string;
  confirmed: boolean;
}
