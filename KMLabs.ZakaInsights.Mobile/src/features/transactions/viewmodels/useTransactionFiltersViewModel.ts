import { useCallback, useEffect, useMemo, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import type { ProviderTransactionQuery, TransactionAccount, TransactionFilterState } from '../models/TransactionApiTypes';
import type { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { buildProviderTransactionQueries, createTransactionFilter, dateRangeFilter, latestStatementMonth, transactionCategoryOptions, transactionCategoryQueries, uniqueProviders } from './transactionFormatting';
import {
  commitTransactionDraft, copyTransactionFilter, hasSingleAccountScope, resetTransactionFilter, validateTransactionDraft, validateTransactionFilter,
} from './transactionFilterDraft';
import { partitionFilterCategories } from './transactionFilterCategories';
import { searchLedger } from './transactionLedgerPresentation';

export function useTransactionFiltersViewModel(client: ITransactionsApiClient, initialFilter: TransactionFilterState, preview = false, ledgerSearch = '', categoryPickerOpen = false) {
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
    const [result, custom] = await Promise.all([
      queries.length ? client.queryTransactions(queries, signal) : Promise.resolve({ transactions: [], summaries: [] }),
      client.getCustomCategories(signal),
    ]);
    return partitionFilterCategories(transactionCategoryOptions(result.transactions, result.summaries), custom);
  }, [categoryScope, client]);
  const categoryChoicesEnabled = categoryScopeReady && (!preview || categoryPickerOpen || Boolean(filter.category.trim()));
  const categoryState = useLoadBoundary(categoryScope, loadCategories, categoryChoicesEnabled);
  const [removedCategory, setRemovedCategory] = useState(false);
  useEffect(() => {
    if (!categoryScopeReady || categoryState.failure ||
      categoryState.activity !== 'idle' || !categoryState.data || !filter.category) return;
    const category = filter.category.trim().toLowerCase();
    if (![...categoryState.data.bank, ...categoryState.data.custom].some((choice) => choice.name.toLowerCase() === category)) {
      setFilter((current) => current === filter ? { ...current, category: '' } : current);
      setRemovedCategory(true);
    }
  }, [categoryState.activity, categoryState.data, categoryState.failure, categoryScopeReady, filter]);

  const selectCategory = (category: string) => {
    setFilter((current) => ({ ...current, category }));
    setRemovedCategory(false);
  };
  const defaultMonth = preview ? latestStatementMonth(accounts) ?? initialFilter.month : initialFilter.month;
  const clear = () => {
    setFilter((current) => resetTransactionFilter(current, defaultMonth, accounts));
    setRemovedCategory(false);
  };
  const apply = () => state.data ? commitTransactionDraft(filter, state.data) : undefined;

  // Preview exactly the same provider/account/date/amount query as the ledger.
  // Debouncing avoids a request for every amount or description keystroke.
  const previewReady = preview && Boolean(state.data) && Object.keys(errors).length === 0;
  const queries = JSON.stringify(previewReady ? buildProviderTransactionQueries(accounts,
    filter.providers.length ? filter.providers : providers, dateRangeFilter(filter), filter.accountSelections) : []);
  const [debouncedQueries, setDebouncedQueries] = useState<string | null>(null);
  useEffect(() => {
    const timer = setTimeout(() => setDebouncedQueries(queries), 300);
    return () => clearTimeout(timer);
  }, [queries]);
  const loadPreview = useCallback(async (signal: AbortSignal) => {
    const values = JSON.parse(debouncedQueries ?? '[]') as ProviderTransactionQuery[];
    if (!values.length) return 0;
    const result = await client.queryTransactions(values, signal);
    if (!Array.isArray(result.transactions)) throw new Error('The transaction response is incomplete.');
    return searchLedger(result.transactions, ledgerSearch).length;
  }, [client, debouncedQueries, ledgerSearch]);
  const previewCurrent = previewReady && debouncedQueries === queries;
  const previewState = useLoadBoundary(debouncedQueries ?? '', loadPreview, previewCurrent);
  const resultCount = previewCurrent && !previewState.failure && previewState.activity === 'idle' ? previewState.data : undefined;

  return { filter, setFilter, accounts, providers, singleAccount, errors, clear, apply, state, refresh, categoryState, removedCategory, selectCategory, categoryScopeReady, resultCount, previewState, defaultMonth };
}