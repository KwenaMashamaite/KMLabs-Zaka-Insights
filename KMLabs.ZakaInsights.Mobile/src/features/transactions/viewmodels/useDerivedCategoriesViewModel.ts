import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { CustomTransactionCategory, TransactionCategory, TransactionFilter, TransactionRecord, TransactionSummary } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { buildProviderTransactionQueries, deriveSummaries, latestStatementMonth, monthEnd, monthKey, monthStart, uniqueProviders } from './transactionFormatting';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface DerivedCategoryItem {
  name: string;
  transactionCount: number;
  summaries: TransactionSummary[];
}

export interface DerivedCategoriesViewModel {
  categories: TransactionCategory[];
  customCategories: CustomTransactionCategory[];
  categoryItems: DerivedCategoryItem[];
  selectedCategory: string;
  month: string;
  isLoading: boolean;
  error: string | null;
  selectCategory: (name: string) => void;
  reload: () => void;
}

export function useDerivedCategoriesViewModel(client: ITransactionsApiClient): DerivedCategoriesViewModel {
  const [categories, setCategories] = useState<TransactionCategory[]>([]);
  const [customCategories, setCustomCategories] = useState<CustomTransactionCategory[]>([]);
  const [transactions, setTransactions] = useState<TransactionRecord[]>([]);
  const [selectedCategory, setSelectedCategory] = useState('');
  const [month, setMonth] = useState(monthKey(new Date()));
  const monthRef = useRef(month);
  const request = useTransactionRequestState();

  const load = useCallback(async () => {
    const result = await request.run(async (signal) => {
      const [loadedCategories, loadedCustomCategories, loadedAccounts] = await Promise.all([
        client.getCategories(signal),
        client.getCustomCategories(signal),
        client.getAccounts(signal),
      ]);
      const effectiveMonth = latestStatementMonth(loadedAccounts) ?? monthRef.current;
      if (effectiveMonth !== monthRef.current) {
        monthRef.current = effectiveMonth;
        setMonth(effectiveMonth);
      }
      const transactionFilter: TransactionFilter = {
        accountNumbers: null,
        category: null,
        description: null,
        flow: null,
        fromDate: monthStart(effectiveMonth),
        toDate: monthEnd(effectiveMonth),
        sort: { sortBy: 1, direction: 2 },
      };
      const transactionResult = await client.queryTransactions(buildProviderTransactionQueries(loadedAccounts, uniqueProviders(loadedAccounts), transactionFilter), signal);
      setCategories(loadedCategories);
      setCustomCategories(loadedCustomCategories);
      setTransactions(transactionResult.transactions ?? []);
      return loadedCategories;
    });

    if (result) {
      setSelectedCategory((current) => current || result[0]?.name || '');
    }
  }, [client, request.run]);

  useEffect(() => {
    void load();
  }, [load]);

  const categoryItems = useMemo(() => {
    const names = Array.from(new Set([...categories.map((category) => category.name), ...customCategories.map((category) => category.name), ...transactions.map((transaction) => transaction.category)]));
    return names.map((name) => {
      const categoryTransactions = transactions.filter((transaction) => (transaction.categoryOverride || transaction.category) === name);
      return { name, transactionCount: categoryTransactions.length, summaries: deriveSummaries(categoryTransactions) };
    });
  }, [categories, customCategories, transactions]);

  return {
    categories,
    customCategories,
    categoryItems,
    selectedCategory,
    month,
    isLoading: request.isLoading,
    error: request.error,
    selectCategory: setSelectedCategory,
    reload: () => void load(),
  };
}
