import { useCallback, useMemo, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { loadCategoryBreakdown, summarizeCategoryBreakdown } from './derivedCategoryData';
import { replaceTransaction } from './transactionDescriptionChanges';

export function useCategoryBreakdownViewModel(client: ITransactionsApiClient, category: string, month: string) {
  const [mode, setMode] = useState<'transactions' | 'breakdown'>('breakdown');
  const [chart, setChart] = useState<'bars' | 'pie'>('bars');
  const load = useCallback((signal: AbortSignal) => loadCategoryBreakdown(client, category, month, signal), [category, client, month]);
  const state = useLoadBoundary(JSON.stringify([category, month]), load);
  const { refresh, updateData } = state;
  const presentation = useMemo(() => summarizeCategoryBreakdown(state.data ?? []), [state.data]);
  const updateTransaction = useCallback((updated: TransactionRecord) => {
    updateData((items) => replaceTransaction(items, updated));
  }, [updateData]);

  const reload = useCallback(() => { void refresh(); }, [refresh]);
  return { state, transactions: state.data ?? [], ...presentation, mode, setMode, chart, setChart, updateTransaction, reload };
}
