import { TransactionSort } from './TransactionSort';

export interface TransactionFilter {
  accountType?: string | null;
  accountNumbers?: string[] | null;
  fromDate?: string | null;
  toDate?: string | null;
  category?: string | null;
  description?: string | null;
  cardReference?: string | null;
  flow?: number | null;
  minimumAmount?: number | null;
  maximumAmount?: number | null;
  minimumMoneyIn?: number | null;
  maximumMoneyIn?: number | null;
  minimumMoneyOut?: number | null;
  maximumMoneyOut?: number | null;
  minimumFee?: number | null;
  maximumFee?: number | null;
  minimumBalance?: number | null;
  maximumBalance?: number | null;
  sort: TransactionSort;
}
