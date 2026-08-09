import { useCallback, useEffect, useMemo, useState } from 'react';
import { CustomTransactionCategory, TransactionAccount, TransactionCategory, TransactionFilter, TransactionRecord, TransactionSummary } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { deriveSummaries, monthEnd, monthKey, monthStart, uniqueProviders } from './transactionFormatting';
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
  const [accounts, setAccounts] = useState<TransactionAccount[]>([]);
  const [selectedCategory, setSelectedCategory] = useState('');
  const month = monthKey(new Date());
  const request = useTransactionRequestState();

  const load = useCallback(async () => {
    const result = await request.run(async (signal) => {
      const [loadedCategories, loadedCustomCategories, loadedAccounts] = await Promise.all([
        client.getCategories(signal),
        client.getCustomCategories(signal),
        client.getAccounts(signal),
      ]);
      const transactionFilter: TransactionFilter = {
        accountNumbers: null,
        category: null,
        description: null,
        flow: null,
        fromDate: monthStart(month),
        toDate: monthEnd(month),
        sort: { by: 'Date', direction: 'Descending' },
      };
      const transactionResult = await client.queryTransactions(uniqueProviders(loadedAccounts), transactionFilter, signal);
      setCategories(loadedCategories);
      setCustomCategories(loadedCustomCategories);
      setTransactions(transactionResult.transactions ?? []);
      return loadedCategories;
    });

    if (result && !selectedCategory) {
      setSelectedCategory(result[0]?.name ?? '');
    }
  }, [client, month, request.run, selectedCategory]);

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
