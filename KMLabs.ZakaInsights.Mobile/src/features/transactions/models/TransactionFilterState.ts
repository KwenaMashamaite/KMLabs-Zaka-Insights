import { TransactionFlow } from './TransactionFlow';
import { TransactionSort } from './TransactionSort';

export interface TransactionFilterState {
  providers: string[];
  accountNumbers: string[];
  accountSelections?: Array<{ provider: string; accountNumber: string }>;
  month: string;
  fromDate?: string;
  toDate?: string;
  category: string;
  description: string;
  flow?: TransactionFlow;
  minimumAmount: string;
  maximumAmount: string;
  minimumMoneyIn?: string;
  maximumMoneyIn?: string;
  minimumMoneyOut?: string;
  maximumMoneyOut?: string;
  minimumFee?: string;
  maximumFee?: string;
  minimumBalance?: string;
  maximumBalance?: string;
  sort: TransactionSort;
}