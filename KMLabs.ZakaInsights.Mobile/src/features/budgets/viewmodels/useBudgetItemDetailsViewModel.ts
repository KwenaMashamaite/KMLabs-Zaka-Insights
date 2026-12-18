import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useFocusEffect } from '@react-navigation/native';
import { errorMessageOf } from '../../../shared/errors/errors';
import { useCallback, useMemo, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { canChangeBudgetItem } from './budgetMutationRules';
import { Budget } from '../models/Budget';
import { BudgetDetailView } from '../models/BudgetDetailView';
import { BudgetItem } from '../models/BudgetItem';
import type { BudgetTransaction } from '../models/BudgetTransaction';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { canonicalBudgetMonth } from './budgetPeriodRules';
import { summarizeBudgetTransactions } from './budgetDetailSeries';

export function useBudgetItemDetailsViewModel(client: IBudgetsApiClient, scope: Budget, original: BudgetItem, overviewActive: boolean) {
  const [detailView, setDetailView] = useWorkspacePosition<BudgetDetailView>('itemSubtab', 'transactions');
  const [transactionRevision, setTransactionRevision] = useState(0);
  const [group, setGroup] = useWorkspacePosition<string | undefined>('spendGroup', undefined);
  const [isDeleting, setIsDeleting] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);
  const deleting = useRef(false);
  const month = canonicalBudgetMonth(scope.month);
  const load = useCallback(async (signal: AbortSignal) => {
    const budget = await client.getBudgetPeriod(scope.id, month, signal);
    if (!budget) return null;
    const item = await client.getBudgetItem(original.id, scope.id, month, signal);
    if (!item || budget.id !== scope.id || canonicalBudgetMonth(budget.month) !== month || item.id !== original.id
      || item.budgetId !== scope.id || canonicalBudgetMonth(item.budgetMonth ?? '') !== month) return null;
    return { budget, item };
  }, [client, month, original.id, scope.id]);

  const itemKey = `${scope.id}:${month}:${original.id}`;
  const focusedItem = useRef<string | null>(null);
  useFocusEffect(useCallback(() => {
    // Keep results across in-screen tabs, but revalidate when returning from another screen.
    if (focusedItem.current === itemKey) setTransactionRevision(value => value + 1);
    focusedItem.current = itemKey;
  }, [itemKey]));
  const state = useLoadBoundary(`budget-item:${itemKey}`, load);
  const data = state.data;
  const editable = !!data && canChangeBudgetItem(data.budget, data.item);
  const loadTransactions = useCallback((signal: AbortSignal, previous?: BudgetTransaction[]) =>
    previous ? Promise.resolve(previous) : client.getBudgetItemTransactions(original.id, signal), [client, original.id]);
  const transactions = useLoadBoundary(`budget-item-transactions:${itemKey}:${transactionRevision}`, loadTransactions, overviewActive && !!data);

  function refresh() {
    if (overviewActive) setTransactionRevision(value => value + 1);
    void state.refresh();
  }

  const series = useMemo(() => summarizeBudgetTransactions(transactions.data ?? []), [transactions.data]);
  const composition = useMemo(() => group ? summarizeBudgetTransactions(transactions.data ?? [], group) : series, [transactions.data, group, series]);

  async function deleteItem(confirmedId: number) {
    if (!editable || confirmedId !== original.id || deleting.current) return false;
    deleting.current = true;
    setIsDeleting(true);
    setActionError(null);
    try {
      await client.deleteBudgetItem(original.id, new AbortController().signal);
      return true;
    } catch (error) {
      setActionError(errorMessageOf(error, 'Couldn’t remove this budget item. Try again.'));
      return false;
    } finally {
      deleting.current = false;
      setIsDeleting(false);
    }
  }

  return { state, data, editable, transactions, refresh, detailView, setDetailView, group, setGroup, series, composition, deleteItem, isDeleting, actionError, clearActionError: () => setActionError(null) };
}
