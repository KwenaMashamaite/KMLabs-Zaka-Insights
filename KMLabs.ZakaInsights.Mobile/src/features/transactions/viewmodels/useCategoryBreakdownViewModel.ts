import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useCallback, useMemo } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { loadCategoryBreakdown, summarizeCategoryBreakdown } from './derivedCategoryData';
import type { TransactionCategoryMatch } from '../models/TransactionCategoryMatch';
import { replaceTransaction } from './transactionDescriptionChanges';

export function useCategoryBreakdownViewModel(client: ITransactionsApiClient, category: string, month: string, matches?: TransactionCategoryMatch[]) {
  const [mode, setMode] = useWorkspacePosition<'transactions' | 'breakdown'>('categoryPanel', 'breakdown');
  const [chart, setChart] = useWorkspacePosition<'bars' | 'pie'>('categoryChart', 'bars');
  const load = useCallback((signal: AbortSignal) => loadCategoryBreakdown(client, category, month, signal, matches), [category, client, month, matches]);
  const state = useLoadBoundary(JSON.stringify([category, month, matches]), load);
  const { refresh, updateData } = state;
  const presentation = useMemo(() => summarizeCategoryBreakdown(state.data ?? []), [state.data]);
  const updateTransaction = useCallback((updated: TransactionRecord) => {
    updateData((items) => replaceTransaction(items, updated));
  }, [updateData]);

  const reload = useCallback(() => { void refresh(); }, [refresh]);
  return { state, transactions: state.data ?? [], ...presentation, mode, setMode, chart, setChart, updateTransaction, reload };
}
