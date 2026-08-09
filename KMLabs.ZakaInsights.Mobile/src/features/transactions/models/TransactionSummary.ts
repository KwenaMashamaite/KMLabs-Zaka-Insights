import { TransactionSummaryItem } from './TransactionSummaryItem';

export interface TransactionSummary {
  name: string;
  total: number;
  items: TransactionSummaryItem[];
}
