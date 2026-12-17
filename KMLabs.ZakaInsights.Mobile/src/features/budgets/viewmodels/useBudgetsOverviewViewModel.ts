import { errorMessageOf } from '../../../shared/errors/errors';
import { useCallback, useEffect, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { canFinalizeBudget } from './budgetMutationRules';
import { Budget } from '../models/Budget';
import { BudgetWorkspaceView } from '../models/BudgetWorkspaceView';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatMonth, monthInputDate, monthKey } from './budgetFormatting';

export function useBudgetsOverviewViewModel(client: IBudgetsApiClient, savedBudgetKey?: string, linkedBudgetKey?: string, linkedBudgetRequestId?: number) {
  const requestedKey = useRef(linkedBudgetKey ?? savedBudgetKey ?? '');
  const exactLink = useRef(linkedBudgetKey);
  const linkIdentity = linkedBudgetKey ? `${linkedBudgetKey}:${linkedBudgetRequestId ?? ''}` : undefined;
  const previousLink = useRef(linkIdentity);
  if (previousLink.current !== linkIdentity) {
    previousLink.current = linkIdentity;
    exactLink.current = linkedBudgetKey;
    if (linkedBudgetKey) requestedKey.current = linkedBudgetKey;
  }
  const previousSavedKey = useRef(savedBudgetKey);
  const freshSavedPeriod = useRef(false);
  if (previousSavedKey.current !== savedBudgetKey) {
    previousSavedKey.current = savedBudgetKey;
    if (savedBudgetKey) {
      requestedKey.current = savedBudgetKey;
      exactLink.current = savedBudgetKey;
      freshSavedPeriod.current = true;
    }
  }
  const finalizing = useRef(false);
  const [workspaceView, setWorkspaceView] = useState<BudgetWorkspaceView>('budgets');
  const [search, setSearch] = useState('');
  const [isFinalizing, setIsFinalizing] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  const load = useCallback(async (signal: AbortSignal) => {
    const key = requestedKey.current;
    const exact = exactLink.current;
    const budgets = await client.getBudgets(signal);
    const today = new Date();
    const match = budgets.find((item) => getBudgetKey(item) === key);
    if (exact && !match) throw new Error('This exact budget period is no longer available.');
    const budget = match
      ?? budgets.find((item) => new Date(item.periodStartDate) <= today && today <= new Date(item.periodEndDate))
      ?? budgets[0] ?? null;
    const items = budget ? (await client.getBudgetItems(monthInputDate(budget.month), undefined, signal))
      .filter((item) => item.budgetId === budget.id && monthKey(item.budgetMonth ?? '') === monthKey(budget.month))
      .sort((a, b) => a.name.localeCompare(b.name)) : [];
    if (!signal.aborted) requestedKey.current = budget ? getBudgetKey(budget) : '';
    return { budgets, budget, items };
  }, [client]);

  const state = useLoadBoundary(`budget-workspace:${linkIdentity ?? ''}`, load);
  useEffect(() => {
    if (linkIdentity) {
      setWorkspaceView('budgets');
      setSearch('');
    }
  }, [linkIdentity]);
  const selectedBudget = state.data?.budget ?? null;
  const selectedKey = selectedBudget ? getBudgetKey(selectedBudget) : undefined;
  useEffect(() => {
    if (!freshSavedPeriod.current) return;
    freshSavedPeriod.current = false;
    if (savedBudgetKey && selectedKey && savedBudgetKey !== selectedKey) void state.loadFresh();
  }, [savedBudgetKey, selectedKey, state.loadFresh]);

  async function selectBudget(key: string) {
    exactLink.current = key;
    requestedKey.current = key;
    setActionError(null);
    await state.loadFresh();
  }

  async function finalize(key: string): Promise<boolean> {
    if (!selectedBudget || getBudgetKey(selectedBudget) !== key || !canFinalizeBudget(selectedBudget) || finalizing.current) return false;
    finalizing.current = true;
    setIsFinalizing(true);
    setActionError(null);
    try {
      const saved = await client.finalizeBudget(selectedBudget.id, new AbortController().signal);
      if (saved.id !== selectedBudget.id || !saved.isFinalized) throw new Error('Finalization was not confirmed.');
      state.updateData((data) => ({
        ...data,
        budget: data.budget?.id === selectedBudget.id ? { ...data.budget, isFinalized: saved.isFinalized } : data.budget,
        budgets: data.budgets.map((budget) => budget.id === selectedBudget.id ? { ...budget, isFinalized: saved.isFinalized } : budget),
      }));
      await state.refresh();
      return true;
    } catch (error) {
      setActionError(errorMessageOf(error, 'Couldn’t finalize the budget. Try again.'));
      return false;
    } finally {
      finalizing.current = false;
      setIsFinalizing(false);
    }
  }

  return { state, selectedBudget, selectBudget, workspaceView, setWorkspaceView, search, setSearch, isFinalizing, actionError, clearActionError: () => setActionError(null), finalize };
}

export function getBudgetKey(budget: Budget): string {
  return `${budget.id}:${monthKey(budget.month)}`;
}

export function getBudgetPeriodLabel(budget: Budget): string {
  return `${formatMonth(budget.month)} · ${formatMonth(budget.periodStartDate)} – ${formatMonth(budget.periodEndDate)}`;
}
