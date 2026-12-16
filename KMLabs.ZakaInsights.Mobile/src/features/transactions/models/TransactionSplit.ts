import type { TransactionRecord } from './TransactionRecord';

export interface TransactionSplit {
  parent: TransactionRecord;
  lines: TransactionRecord[];
}
