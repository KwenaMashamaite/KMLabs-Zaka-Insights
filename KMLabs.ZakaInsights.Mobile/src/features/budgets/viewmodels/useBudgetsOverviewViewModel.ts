import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { errorMessageOf } from '../../../shared/errors/errors';
import { useCallback, useEffect, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { canFinalizeBudget } from './budgetMutationRules';
import type { BudgetPeriodOption } from '../models/BudgetPeriodOption';
import type { BudgetWorkspaceLoad } from '../models/BudgetWorkspaceLoad';
import { BudgetWorkspaceView } from '../models/BudgetWorkspaceView';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatMonth, monthInputDate, monthKey } from './budgetFormatting';

export function useBudgetsOverviewViewModel(client: IBudgetsApiClient, savedBudgetKey?: string, linkedBudgetKey?: string, linkedBudgetRequestId?: number, savedPeriodRevision?: object) {
  const periodCatalog = useRef<{ client: IBudgetsApiClient; choices?: BudgetPeriodOption[] }>({ client });
  if (periodCatalog.current.client !== client) periodCatalog.current = { client };
  const previousRevision = useRef(savedPeriodRevision);
  if (previousRevision.current !== savedPeriodRevision) {
    previousRevision.current = savedPeriodRevision;
    periodCatalog.current = { client };
  }
  const [resumedPeriodKey, rememberPeriod] = useWorkspacePosition<string | undefined>('budgetPeriod', undefined);
  const requestedKey = useRef(resumedPeriodKey ?? linkedBudgetKey ?? savedBudgetKey ?? '');
  const exactLink = useRef(resumedPeriodKey ? undefined : linkedBudgetKey);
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
  const mutating = useRef(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const [workspaceView, setWorkspaceView] = useWorkspacePosition<BudgetWorkspaceView>('budgetPanel', 'budgets');
  const [search, setSearch] = useWorkspacePosition('budgetSearch', '');
  const [isFinalizing, setIsFinalizing] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  const load = useCallback(async (signal: AbortSignal): Promise<BudgetWorkspaceLoad> => {
    const key = requestedKey.current;
    const exact = exactLink.current;
    const catalog = periodCatalog.current;
    const budgets = catalog.choices ?? await client.getBudgetPeriods(signal);
    if (!signal.aborted && catalog === periodCatalog.current) catalog.choices = budgets;
    const today = new Date();
    const match = budgets.find((item) => getBudgetKey(item) === key);
    if (exact && !match) throw new Error('This exact budget period is no longer available.');
    const selected = match
      ?? budgets.find((item) => new Date(item.periodStartDate) <= today && today <= new Date(item.periodEndDate))
      ?? budgets[0] ?? null;
    if (!selected) return { budgets, budget: null, items: [] };
    const month = monthInputDate(selected.month);
    const budget = await client.getBudgetPeriod(selected.id, month, signal);
    if (!budget || getBudgetKey(budget) !== getBudgetKey(selected)) throw new Error('This exact budget period is no longer available.');
    const items = await client.getBudgetItems(selected.id, month, signal);
    if (!signal.aborted) {
      requestedKey.current = getBudgetKey(budget);
      rememberPeriod(requestedKey.current);
    }
    return { budgets, budget, items: items
      .filter(item => item.budgetId === selected.id && monthKey(item.budgetMonth ?? '') === monthKey(month))
      .sort((a, b) => a.name.localeCompare(b.name)) };
  }, [client, rememberPeriod]);

  const state = useLoadBoundary(`budget-workspace:${linkIdentity ?? ''}`, load);
  const previousWorkspaceLink = useRef(linkIdentity);
  useEffect(() => {
    const changed = previousWorkspaceLink.current !== linkIdentity;
    previousWorkspaceLink.current = linkIdentity;
    if (linkIdentity && changed) {
      setWorkspaceView('budgets');
      setSearch('');
    }
  }, [linkIdentity, setSearch, setWorkspaceView]);
  const selectedBudget = state.data?.budget ?? null;
  const selectedKey = selectedBudget ? getBudgetKey(selectedBudget) : undefined;
  useEffect(() => {
    if (!freshSavedPeriod.current) return;
    freshSavedPeriod.current = false;
    if (savedBudgetKey && selectedKey && savedBudgetKey !== selectedKey) void state.loadFresh();
  }, [savedBudgetKey, selectedKey, state.loadFresh]);

  async function refresh() {
    periodCatalog.current = { client };
    await state.refresh();
  }

  async function selectBudget(key: string) {
    if (key === requestedKey.current) return;
    exactLink.current = key;
    requestedKey.current = key;
    rememberPeriod(key);
    setActionError(null);
    await state.loadFresh();
  }

  async function finalize(key: string): Promise<boolean> {
    if (!selectedBudget || getBudgetKey(selectedBudget) !== key || !canFinalizeBudget(selectedBudget) || mutating.current) return false;
    mutating.current = true;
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
      const catalog = periodCatalog.current;
      catalog.choices = catalog.choices?.map(period => period.id === selectedBudget.id ? { ...period, isFinalized: true } : period);
      await state.refresh();
      return true;
    } catch (error) {
      setActionError(errorMessageOf(error, 'Couldn’t finalize the budget. Try again.'));
      return false;
    } finally {
      mutating.current = false;
      setIsFinalizing(false);
    }
  }

  async function deletePeriod(key: string): Promise<boolean> {
    if (!selectedBudget || getBudgetKey(selectedBudget) !== key || selectedBudget.isFinalized || mutating.current) return false;
    mutating.current = true;
    setIsDeleting(true);
    setActionError(null);
    try {
      const { id } = selectedBudget;
      await client.deleteBudget(id, new AbortController().signal);
      periodCatalog.current = { client };
      exactLink.current = undefined;
      requestedKey.current = '';
      rememberPeriod(undefined);
      state.updateData(data => ({
        ...data,
        budgets: data.budgets.filter(period => period.id !== id),
        budget: data.budget?.id === id ? null : data.budget,
        items: data.budget?.id === id ? [] : data.items,
      }));
      await state.refresh();
      return true;
    } catch (error) {
      const message = errorMessageOf(error, 'Couldn’t delete the budget. Try again.');
      if (message.toLowerCase().includes('finalized')) await state.refresh();
      setActionError(message);
      return false;
    } finally {
      mutating.current = false;
      setIsDeleting(false);
    }
  }

  return { state, selectedBudget, selectBudget, refresh, workspaceView, setWorkspaceView, search, setSearch, isFinalizing, isDeleting, actionError, clearActionError: () => setActionError(null), finalize, deletePeriod };
}

export function getBudgetKey(budget: BudgetPeriodOption): string {
  return `${budget.id}:${monthKey(budget.month)}`;
}

export function getBudgetPeriodLabel(budget: BudgetPeriodOption): string {
  return `${formatMonth(budget.month)} · ${formatMonth(budget.periodStartDate)} – ${formatMonth(budget.periodEndDate)}`;
}
