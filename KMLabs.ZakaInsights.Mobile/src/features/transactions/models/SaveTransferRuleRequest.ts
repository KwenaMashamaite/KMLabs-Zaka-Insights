export interface SaveTransferRuleRequest {
  name: string;
  type: 0 | 1;
  sourceProvider: string;
  sourceAccountNumber: string;
  sourceTransactionId: number;
  destinationProvider: string;
  destinationAccountNumber: string;
  destinationTransactionId: number;
  applyToExistingTransactions: boolean;
  applyToFutureTransactions: boolean;
}
