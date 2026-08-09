export interface SalaryApiResponse<T> {
  data?: T | null;
  message: string;
  success: boolean;
}
