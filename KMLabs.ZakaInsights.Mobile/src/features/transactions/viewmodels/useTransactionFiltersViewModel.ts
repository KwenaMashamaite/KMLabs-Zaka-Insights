import { useCallback, useMemo, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import type { TransactionAccount, TransactionFilterState } from '../models/TransactionApiTypes';
import type { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { createTransactionFilter, uniqueProviders } from './transactionFormatting';
import {
  commitTransactionDraft, copyTransactionFilter, hasSingleAccountScope, validateTransactionDraft, validateTransactionFilter,
} from './transactionFilterDraft';

export function useTransactionFiltersViewModel(client: ITransactionsApiClient, initialFilter: TransactionFilterState) {
  const [filter, setFilter] = useState(() => copyTransactionFilter(initialFilter));
  const load = useCallback((signal: AbortSignal) => client.getAccounts(signal), [client]);
  const { refresh, ...state } = useLoadBoundary('transaction-filter-accounts', load);
  const accounts: TransactionAccount[] = state.data ?? [];
  const providers = uniqueProviders(accounts).sort((a, b) => a.localeCompare(b));
  const singleAccount = hasSingleAccountScope(accounts, filter);
  const errors = useMemo(() => state.data ? validateTransactionDraft(filter, state.data) : validateTransactionFilter(filter, false), [filter, state.data]);
  const clear = () => setFilter(createTransactionFilter(initialFilter.month));
  const apply = () => state.data ? commitTransactionDraft(filter, state.data) : undefined;

  return { filter, setFilter, accounts, providers, singleAccount, errors, clear, apply, state, refresh };
}