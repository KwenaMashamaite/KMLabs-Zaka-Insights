import type { TransactionRecord } from '../../transactions/models/TransactionRecord';

export interface BudgetTransaction {
  provider: string;
  date: string;
  description: string;
  category: string;
  amount: number;
  accountNumber?: string | null;
  isMoneyIn: boolean;
  name?: string | null;
  ledgerTransaction?: TransactionRecord | null;
}
