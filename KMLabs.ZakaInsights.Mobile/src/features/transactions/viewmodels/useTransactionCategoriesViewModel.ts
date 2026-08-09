import { useCallback, useEffect, useMemo, useState } from 'react';
import { CustomTransactionCategory, TransactionCategory } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface TransactionCategoriesViewModel {
  categories: TransactionCategory[];
  customCategories: CustomTransactionCategory[];
  search: string;
  newCategoryName: string;
  isLoading: boolean;
  error: string | null;
  setSearch: (value: string) => void;
  setNewCategoryName: (value: string) => void;
  createCategory: () => Promise<boolean>;
  reload: () => void;
}

export function useTransactionCategoriesViewModel(client: ITransactionsApiClient): TransactionCategoriesViewModel {
  const [categories, setCategories] = useState<TransactionCategory[]>([]);
  const [customCategories, setCustomCategories] = useState<CustomTransactionCategory[]>([]);
  const [search, setSearch] = useState('');
  const [newCategoryName, setNewCategoryName] = useState('');
  const request = useTransactionRequestState();

  const load = useCallback(async () => {
    const result = await request.run(async (signal) => {
      const [loadedCategories, loadedCustomCategories] = await Promise.all([client.getCategories(signal), client.getCustomCategories(signal)]);
      setCategories(loadedCategories);
      setCustomCategories(loadedCustomCategories);
      return loadedCategories;
    });
    return result;
  }, [client, request.run]);

  useEffect(() => {
    void load();
  }, [load]);

  const createCategory = useCallback(async () => {
    if (!newCategoryName.trim()) {
      return false;
    }

    const created = await request.run((signal) => client.createCustomCategory(newCategoryName.trim(), signal));
    if (created) {
      setCustomCategories((current) => [...current, created]);
      setNewCategoryName('');
      return true;
    }

    return false;
  }, [client, newCategoryName, request.run]);

  const filteredCategories = useMemo(() => categories.filter((category) => category.name.toLowerCase().includes(search.trim().toLowerCase())), [categories, search]);
  const filteredCustomCategories = useMemo(() => customCategories.filter((category) => category.name.toLowerCase().includes(search.trim().toLowerCase())), [customCategories, search]);

  return { categories: filteredCategories, customCategories: filteredCustomCategories, search, newCategoryName, isLoading: request.isLoading, error: request.error, setSearch, setNewCategoryName, createCategory, reload: () => void load() };
}
