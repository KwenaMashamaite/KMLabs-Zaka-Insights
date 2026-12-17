import { useCallback, useEffect, useMemo, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import type { ProviderTransactionQuery, TransactionAccount, TransactionFilterState } from '../models/TransactionApiTypes';
import type { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { createTransactionFilter, transactionCategoryOptions, transactionCategoryQueries, uniqueProviders } from './transactionFormatting';
import {
  commitTransactionDraft, copyTransactionFilter, hasSingleAccountScope, normalizeTransactionSort, validateTransactionDraft, validateTransactionFilter,
} from './transactionFilterDraft';

export function useTransactionFiltersViewModel(client: ITransactionsApiClient, initialFilter: TransactionFilterState) {
  const [filter, setFilter] = useState(() => copyTransactionFilter(initialFilter));
  const load = useCallback((signal: AbortSignal) => client.getAccounts(signal), [client]);
  const { refresh, ...state } = useLoadBoundary('transaction-filter-accounts', load);
  const accounts: TransactionAccount[] = state.data ?? [];
  const providers = uniqueProviders(accounts).sort((a, b) => a.localeCompare(b));
  const singleAccount = hasSingleAccountScope(accounts, filter);
  const errors = useMemo(() => state.data ? validateTransactionDraft(filter, state.data) : validateTransactionFilter(filter, false), [filter, state.data]);
  const categoryScopeDraft = {
    ...createTransactionFilter(filter.month), providers: filter.providers, accountNumbers: filter.accountNumbers,
    accountSelections: filter.accountSelections, fromDate: filter.fromDate, toDate: filter.toDate,
  };
  const categoryScopeErrors = validateTransactionDraft(categoryScopeDraft, accounts);
  const categoryScopeReady = Boolean(state.data) && !categoryScopeErrors.period && !categoryScopeErrors.scope;
  const categoryScope = JSON.stringify(categoryScopeReady ? transactionCategoryQueries(accounts, categoryScopeDraft) : []);
  const loadCategories = useCallback(async (signal: AbortSignal) => {
    const queries = JSON.parse(categoryScope) as ProviderTransactionQuery[];
    if (!queries.length) return [];
    const result = await client.queryTransactions(queries, signal);
    return transactionCategoryOptions(result.transactions, result.summaries);
  }, [categoryScope, client]);
  const categoryState = useLoadBoundary(categoryScope, loadCategories);
  const [removedCategory, setRemovedCategory] = useState(false);
  useEffect(() => {
    if (!categoryScopeReady || categoryState.failure ||
      categoryState.activity !== 'idle' || !categoryState.data || !filter.category) return;
    const category = filter.category.trim().toLowerCase();
    if (!categoryState.data.some((choice) => choice.toLowerCase() === category)) {
      setFilter((current) => current === filter ? { ...current, category: '' } : current);
      setRemovedCategory(true);
    }
  }, [categoryState.activity, categoryState.data, categoryState.failure, categoryScopeReady, filter]);

  const selectCategory = (category: string) => {
    setFilter((current) => ({ ...current, category }));
    setRemovedCategory(false);
  };
  const clear = () => {
    setFilter((current) => normalizeTransactionSort({ ...createTransactionFilter(initialFilter.month), sort: current.sort }, accounts));
    setRemovedCategory(false);
  };
  const apply = () => state.data ? commitTransactionDraft(filter, state.data) : undefined;

  return { filter, setFilter, accounts, providers, singleAccount, errors, clear, apply, state, refresh, categoryState, removedCategory, selectCategory, categoryScopeReady };
}