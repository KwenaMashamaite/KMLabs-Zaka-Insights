export interface TransactionApiResponse<T> {
  success: boolean;
  message: string;
  data?: T | null;
}
