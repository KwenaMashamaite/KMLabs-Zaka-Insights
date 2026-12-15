import { useCallback, useMemo, useState } from 'react';
import { LoadFailure } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { TransactionFilter, TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { replaceTransaction } from './transactionDescriptionChanges';
import { buildProviderTransactionQueries, monthEnd, monthStart, uniqueProviders } from './transactionFormatting';

export interface CategoryBreakdownViewModel {
  category: string;
  month: string;
  transactions: TransactionRecord[];
  total: number;
  breakdown: Array<{ name: string; amount: number; percentage: number }>;
  mode: 'transactions' | 'breakdown';
  isLoading: boolean;
  error: LoadFailure | null;
  refreshFailure: LoadFailure | null;
  reload: () => void;
  updateTransaction: (transaction: TransactionRecord) => void;
  setMode: (mode: 'transactions' | 'breakdown') => void;
}

export function useCategoryBreakdownViewModel(client: ITransactionsApiClient, category: string, month: string): CategoryBreakdownViewModel {
  const [mode, setMode] = useState<'transactions' | 'breakdown'>('breakdown');
  const load = useCallback(async (signal: AbortSignal) => {
    const accounts = await client.getAccounts(signal);
    const filter: TransactionFilter = {
      accountNumbers: null,
      category,
      description: null,
      flow: null,
      fromDate: monthStart(month),
      toDate: monthEnd(month),
      sort: { sortBy: 8, direction: 2 },
    };
    const result = await client.queryTransactions(buildProviderTransactionQueries(accounts, uniqueProviders(accounts), filter), signal);
    if (!Array.isArray(result.transactions)) {
      throw new Error('The transaction response is incomplete.');
    }
    return result.transactions;
  }, [category, client, month]);
  const { data, failure, activity, refresh, updateData } = useLoadBoundary(category + ':' + month, load);
  const transactions = data ?? [];
  const updateTransaction = useCallback((updated: TransactionRecord) => {
    updateData((items) => replaceTransaction(items, updated));
  }, [updateData]);
  const total = useMemo(() => transactions.reduce((sum, transaction) => sum + Math.abs(transaction.moneyIn ?? transaction.moneyOut ?? transaction.fee ?? 0), 0), [transactions]);
  const breakdown = useMemo(() => {
    const grouped = new Map<string, number>();
    transactions.forEach((transaction) => {
      const name = transaction.categoryOverride || transaction.category;
      grouped.set(name, (grouped.get(name) ?? 0) + Math.abs(transaction.moneyIn ?? transaction.moneyOut ?? transaction.fee ?? 0));
    });
    return Array.from(grouped.entries()).map(([name, amount]) => ({ name, amount, percentage: total === 0 ? 0 : amount / total })).sort((left, right) => right.amount - left.amount);
  }, [total, transactions]);

  return {
    category, month, transactions, total, breakdown, mode, setMode, updateTransaction,
    isLoading: data === undefined && !failure,
    error: data === undefined ? failure : null,
    refreshFailure: data !== undefined ? failure : null,
    reload: () => { void refresh(); },
  };
}
