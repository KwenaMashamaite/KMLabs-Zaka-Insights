import { TransactionFlow } from './TransactionFlow';
import { TransactionSort } from './TransactionSort';

export interface TransactionFilterState {
  providers: string[];
  accountNumbers: string[];
  month: string;
  category: string;
  description: string;
  flow?: TransactionFlow;
  minimumAmount: string;
  maximumAmount: string;
  sort: TransactionSort;
}
