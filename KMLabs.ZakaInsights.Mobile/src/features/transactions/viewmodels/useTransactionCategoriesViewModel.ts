import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useCallback, useMemo } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { TransactionCategory } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { filterGroupingCategories } from './groupingCategoryDraft';
import { latestStatementMonth, monthKey } from './transactionFormatting';

export function useTransactionCategoriesViewModel(client: ITransactionsApiClient, initialMonth?: string) {
  const [search, setSearch] = useWorkspacePosition('categoriesSearch', '');
  const load = useCallback(async (signal: AbortSignal, previous: { month: string } | undefined) => {
    const [categories, labels, accounts] = await Promise.all([
      client.getCategories(signal), client.getCustomCategories(signal), client.getAccounts(signal),
    ]);
    if (!Array.isArray(categories) || !Array.isArray(labels)) {
      throw new Error('The category response is incomplete.');
    }
    return { categories, labels, month: initialMonth ?? previous?.month ?? latestStatementMonth(accounts) ?? monthKey(new Date()) };
  }, [client, initialMonth]);
  const state = useLoadBoundary(initialMonth ?? 'managed-categories', load);
  const items = useMemo(() => filterGroupingCategories(state.data?.categories ?? [], search), [search, state.data]);
  function updateCategory(created: TransactionCategory) {
    state.updateData((data) => ({ ...data, categories: [...data.categories.filter((item) => item.id !== created.id), created]
      .sort((left, right) => left.name.localeCompare(right.name)) }));
  }
  return { state, items, search, setSearch, updateCategory };
}
