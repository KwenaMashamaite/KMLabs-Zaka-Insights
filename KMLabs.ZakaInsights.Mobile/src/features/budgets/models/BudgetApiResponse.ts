export interface BudgetApiResponse<T> {
  success: boolean;
  message: string;
  data?: T | null;
}
