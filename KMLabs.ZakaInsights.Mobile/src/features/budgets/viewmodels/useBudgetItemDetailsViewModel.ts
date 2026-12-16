import { errorMessageOf } from '../../../shared/errors/errors';
import { useCallback, useMemo, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { canChangeBudgetItem } from './budgetMutationRules';
import { Budget } from '../models/Budget';
import { BudgetDetailView } from '../models/BudgetDetailView';
import { BudgetItem } from '../models/BudgetItem';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { canonicalBudgetMonth } from './budgetPeriodRules';
import { summarizeBudgetTransactions } from './budgetDetailSeries';

export function useBudgetItemDetailsViewModel(client: IBudgetsApiClient, scope: Budget, original: BudgetItem) {
  const [detailView, setDetailView] = useState<BudgetDetailView>('transactions');
  const [group, setGroup] = useState<string | undefined>();
  const [isDeleting, setIsDeleting] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);
  const deleting = useRef(false);
  const month = canonicalBudgetMonth(scope.month);
  const load = useCallback(async (signal: AbortSignal) => {
    const [budgets, allItems] = await Promise.all([client.getBudgets(signal), client.getBudgetItems(month, undefined, signal)]);
    const budget = budgets.find((candidate) => candidate.id === scope.id && canonicalBudgetMonth(candidate.month) === month);
    const items = allItems.filter((candidate) => candidate.budgetId === scope.id && canonicalBudgetMonth(candidate.budgetMonth ?? '') === month);
    const item = items.find((candidate) => candidate.id === original.id);
    if (!budget || !item) return null;

    const transactions = await client.getBudgetItemTransactions(item.id, signal);
    return { budget, item, items, transactions };
  }, [client, month, original.id, scope.id]);

  const state = useLoadBoundary(`budget-item:${scope.id}:${month}:${original.id}`, load);
  const data = state.data;
  const editable = !!data && canChangeBudgetItem(data.budget, data.item);
  const series = useMemo(() => summarizeBudgetTransactions(data?.transactions ?? []), [data?.transactions]);
  const composition = useMemo(() => group ? summarizeBudgetTransactions(data?.transactions ?? [], group) : series, [data?.transactions, group, series]);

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

  return { state, data, editable, detailView, setDetailView, group, setGroup, series, composition, deleteItem, isDeleting, actionError, clearActionError: () => setActionError(null) };
}
