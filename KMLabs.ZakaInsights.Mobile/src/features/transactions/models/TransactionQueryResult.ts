import { TransactionRecord } from './TransactionRecord';
import { TransactionSummary } from './TransactionSummary';

export interface TransactionQueryResult {
  transactions: TransactionRecord[];
  summaries: TransactionSummary[];
}
