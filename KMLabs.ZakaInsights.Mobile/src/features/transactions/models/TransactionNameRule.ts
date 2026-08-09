export interface TransactionNameRule {
  provider: string;
  id: number;
  transactionId?: number | null;
  name: string;
  description: string;
  applyToFutureTransactions: boolean;
  createdAtUtc: string;
}
