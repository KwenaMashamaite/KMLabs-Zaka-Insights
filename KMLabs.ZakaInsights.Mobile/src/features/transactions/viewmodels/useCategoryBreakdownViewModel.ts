import { useCallback, useEffect, useMemo, useState } from 'react';
import { TransactionFilter, TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { buildProviderTransactionQueries, monthEnd, monthStart, uniqueProviders } from './transactionFormatting';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface CategoryBreakdownViewModel {
  category: string;
  month: string;
  transactions: TransactionRecord[];
  total: number;
  breakdown: Array<{ name: string; amount: number; percentage: number }>;
  mode: 'transactions' | 'breakdown';
  isLoading: boolean;
  error: string | null;
  reload: () => void;
  setMode: (mode: 'transactions' | 'breakdown') => void;
}

export function useCategoryBreakdownViewModel(client: ITransactionsApiClient, category: string, month: string): CategoryBreakdownViewModel {
  const [transactions, setTransactions] = useState<TransactionRecord[]>([]);
  const [mode, setMode] = useState<'transactions' | 'breakdown'>('breakdown');
  const request = useTransactionRequestState();

  const load = useCallback(async () => {
    const result = await request.run(async (signal) => {
      const loadedAccounts = await client.getAccounts(signal);
      const transactionFilter: TransactionFilter = {
        accountNumbers: null,
        category,
        description: null,
        flow: null,
        fromDate: monthStart(month),
        toDate: monthEnd(month),
        sort: { sortBy: 8, direction: 2 },
      };
      const transactionResult = await client.queryTransactions(buildProviderTransactionQueries(loadedAccounts, uniqueProviders(loadedAccounts), transactionFilter), signal);
      setTransactions(transactionResult.transactions ?? []);
      return transactionResult.transactions ?? [];
    });
    return result;
  }, [category, client, month, request.run]);

  useEffect(() => {
    void load();
  }, [load]);

  const total = useMemo(() => transactions.reduce((sum, transaction) => sum + Math.abs(transaction.moneyIn ?? transaction.moneyOut ?? transaction.fee ?? 0), 0), [transactions]);
  const breakdown = useMemo(() => {
    const grouped = new Map<string, number>();
    transactions.forEach((transaction) => {
      const name = transaction.categoryOverride || transaction.category;
      grouped.set(name, (grouped.get(name) ?? 0) + Math.abs(transaction.moneyIn ?? transaction.moneyOut ?? transaction.fee ?? 0));
    });
    return Array.from(grouped.entries()).map(([name, amount]) => ({ name, amount, percentage: total === 0 ? 0 : amount / total })).sort((left, right) => right.amount - left.amount);
  }, [total, transactions]);

  return { category, month, transactions, total, breakdown, mode, setMode, isLoading: request.isLoading, error: request.error, reload: () => void load() };
}
