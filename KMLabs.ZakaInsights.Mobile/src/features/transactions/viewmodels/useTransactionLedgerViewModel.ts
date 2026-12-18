import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useCallback, useEffect, useMemo, useState } from 'react';
import { replaceTransaction } from './transactionDescriptionChanges';
import { LoadSnapshot } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { TransactionAccount, TransactionFilterState, TransactionRecord, TransactionSort, TransactionSummary } from '../models/TransactionApiTypes';
import { LedgerData, loadTransactionLedger } from './loadTransactionLedger';
import { normalizeTransactionSort, selectTransactionSort } from './transactionFilterDraft';
import { createTransactionFilter } from './transactionFormatting';
import { ledgerRowKey, searchLedger } from './transactionLedgerPresentation';
import { sortLedgerTransactions } from './sortLedgerTransactions';

export interface TransactionLedgerViewModel {
  state: LoadSnapshot<LedgerData>;
  filter: TransactionFilterState;
  transactions: TransactionRecord[];
  summaries: TransactionSummary[];
  accounts: TransactionAccount[];
  search: string;
  visibleTransactions: TransactionRecord[];
  setSearch: (value: string) => void;
  setSort: (value: TransactionSort) => void;
  updateTransaction: (transaction: TransactionRecord) => void;
  refresh: () => Promise<void>;
}

export function useTransactionLedgerViewModel(client: ITransactionsApiClient, initialFilter?: TransactionFilterState): TransactionLedgerViewModel {
  const [search, setSearch] = useWorkspacePosition('ledgerSearch', '');
  const [retainedSearchRow, setRetainedSearchRow] = useState<{ key: string; search: string } | null>(null);
  const filterKey = JSON.stringify(initialFilter ?? null);
  const [sortOverride, setSortOverride] = useWorkspacePosition<{ filterKey: string; sort: TransactionSort } | undefined>('ledgerSort', undefined);
  useEffect(() => {
    setSortOverride((current) => current?.filterKey === filterKey ? current : undefined);
  }, [filterKey]);
  const route = useMemo(() => ({ filter: initialFilter, defaults: createTransactionFilter() }), [filterKey]);
  const load = useCallback(
    (signal: AbortSignal, previous: LedgerData | undefined) => loadTransactionLedger(client, route.filter, route.defaults, signal, previous),
    [client, route],
  );
  const { refresh, updateData, ...state } = useLoadBoundary(filterKey, load);
  const transactions = state.data?.transactions ?? [];
  const baseFilter = state.data?.filter ?? route.filter ?? route.defaults;
  const activeFilter = state.data && sortOverride?.filterKey === filterKey
    ? normalizeTransactionSort(selectTransactionSort(baseFilter, sortOverride.sort), state.data.accounts)
    : baseFilter;
  const updateTransaction = useCallback((updated: TransactionRecord) => {
    const previous = transactions.find((item) => ledgerRowKey(item) === ledgerRowKey(updated));
    if (previous && search.trim() && searchLedger([previous], search).length) {
      setRetainedSearchRow({ key: ledgerRowKey(updated), search });
    }
    updateData((data) => ({ ...data, transactions: replaceTransaction(data.transactions, updated) }));
  }, [search, transactions, updateData]);
  const visibleTransactions = useMemo(() => {
    const retainedKey = retainedSearchRow?.search === search ? retainedSearchRow.key : undefined;
    const matches = searchLedger(transactions, search, retainedKey);
    return sortLedgerTransactions(matches, activeFilter.sort);
  }, [transactions, search, retainedSearchRow, activeFilter.sort]);

  return {
    state,
    accounts: state.data?.accounts ?? [],
    filter: activeFilter,
    transactions,
    summaries: state.data?.summaries ?? [],
    search,
    visibleTransactions,
    setSearch: (value) => { setRetainedSearchRow(null); setSearch(value); },
    updateTransaction,
    setSort: (sort) => { if (state.data) setSortOverride({ filterKey, sort }); },
    refresh,
  };
}