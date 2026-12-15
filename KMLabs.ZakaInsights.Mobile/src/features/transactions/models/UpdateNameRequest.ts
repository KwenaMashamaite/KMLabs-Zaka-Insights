export interface UpdateNameRequest {
  name: string;
  applyToMatchingTransactions: boolean;
  applyToFutureTransactions: boolean;
}
