import { useCallback, useMemo, useRef, useState } from 'react';
import { Budget } from '../models/Budget';
import { BudgetBreakdownEntry } from '../models/BudgetBreakdownEntry';
import { BudgetItem } from '../models/BudgetItem';
import { BudgetWorkspaceView } from '../models/BudgetWorkspaceView';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatMonth, monthInputDate, monthKey } from './budgetFormatting';

export interface BudgetsOverviewViewModel {
  actionError: string | null;
  budgetedAmount: number;
  budgets: Budget[];
  breakdownEntries: BudgetBreakdownEntry[];
  error: string | null;
  filteredItems: BudgetItem[];
  isFinalizing: boolean;
  isLoading: boolean;
  isLoadingItems: boolean;
  remainingAmount: number;
  reload: () => Promise<void>;
  search: string;
  selectedBudget: Budget | null;
  selectedBudgetKey: string;
  selectedItems: BudgetItem[];
  setSearch: (value: string) => void;
  setSelectedBudgetKey: (value: string) => void;
  setWorkspaceView: (value: BudgetWorkspaceView) => void;
  totalAmount: number;
  unallocatedItem: BudgetItem | null;
  workspaceView: BudgetWorkspaceView;
  finalize: () => Promise<boolean>;
}

export function useBudgetsOverviewViewModel(client: IBudgetsApiClient): BudgetsOverviewViewModel {
  const [budgets, setBudgets] = useState<Budget[]>([]);
  const [items, setItems] = useState<BudgetItem[]>([]);
  const [selectedBudgetKey, setSelectedBudgetKeyState] = useState('');
  const selectedBudgetKeyRef = useRef('');
  const [workspaceView, setWorkspaceView] = useState<BudgetWorkspaceView>('budgets');
  const [search, setSearch] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [isLoadingItems, setIsLoadingItems] = useState(false);
  const [isFinalizing, setIsFinalizing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const selectedBudget = useMemo(
    () => budgets.find((budget) => budgetKey(budget) === selectedBudgetKey) ?? budgets[0] ?? null,
    [budgets, selectedBudgetKey],
  );

  const selectedItems = useMemo(
    () => items
      .filter((item) => item.budgetId === selectedBudget?.id && monthKey(item.budgetMonth ?? '') === monthKey(selectedBudget?.month ?? ''))
      .filter((item) => !item.isComponent)
      .sort((left, right) => Number(left.isSystemGenerated) - Number(right.isSystemGenerated) || left.name.localeCompare(right.name)),
    [items, selectedBudget],
  );

  const filteredItems = useMemo(() => {
    const normalized = search.trim().toLowerCase();
    if (!normalized) {
      return selectedItems;
    }

    return selectedItems.filter((item) => `${item.name} ${item.transactionCount} ${item.isRecurring ? 'recurring' : ''}`.toLowerCase().includes(normalized));
  }, [search, selectedItems]);

  const unallocatedItem = useMemo(
    () => selectedItems.find((item) => item.isSystemGenerated && item.name.toLowerCase().includes('unallocated')) ?? null,
    [selectedItems],
  );

  const totalAmount = selectedBudget?.amount ?? 0;
  const budgetedAmount = selectedBudget ? Math.max(0, selectedBudget.amount - selectedBudget.availableAmount) : 0;
  const remainingAmount = selectedBudget ? Math.max(0, selectedBudget.amount - budgetedAmount - (unallocatedItem?.spentAmount ?? 0)) : 0;

  const breakdownEntries = useMemo<BudgetBreakdownEntry[]>(() => selectedItems
    .filter((item) => !isIncomeSystemItem(item))
    .map((item) => ({
      amount: item.amount,
      isSystemGenerated: item.isSystemGenerated,
      name: item.name,
      spentAmount: item.spentAmount,
      transactionCount: item.transactionCount,
    }))
    .sort((left, right) => right.amount - left.amount), [selectedItems]);

  const loadItems = useCallback(async (budget: Budget | null, signal: AbortSignal) => {
    if (!budget) {
      setItems([]);
      return;
    }

    setIsLoadingItems(true);
    try {
      setItems(await client.getBudgetItems(monthInputDate(budget.month), undefined, signal));
    } finally {
      setIsLoadingItems(false);
    }
  }, [client]);

  const reload = useCallback(async () => {
    const controller = new AbortController();
    setIsLoading(true);
    setError(null);
    setActionError(null);

    try {
      const result = await client.getBudgets(controller.signal);
      setBudgets(result);
      const currentKey = selectedBudgetKeyRef.current;
      const nextKey = result.some((budget) => budgetKey(budget) === currentKey) ? currentKey : chooseInitialBudget(result);
      selectedBudgetKeyRef.current = nextKey;
      setSelectedBudgetKeyState(nextKey);
      await loadItems(result.find((budget) => budgetKey(budget) === nextKey) ?? result[0] ?? null, controller.signal);
    } catch (requestError) {
      if (requestError instanceof Error && requestError.name === 'AbortError') {
        return;
      }
      setBudgets([]);
      setItems([]);
      setError(requestError instanceof Error ? requestError.message : 'Budgets could not be loaded.');
    } finally {
      setIsLoading(false);
    }
  }, [client, loadItems]);

  const selectBudget = useCallback(async (value: string) => {
    selectedBudgetKeyRef.current = value;
    setSelectedBudgetKeyState(value);
    setActionError(null);
    const budget = budgets.find((item) => budgetKey(item) === value) ?? null;
    const controller = new AbortController();
    try {
      await loadItems(budget, controller.signal);
    } catch (requestError) {
      if (requestError instanceof Error && requestError.name === 'AbortError') {
        return;
      }
      setActionError(requestError instanceof Error ? requestError.message : 'Budget items could not be loaded.');
    }
  }, [budgets, loadItems]);

  const finalize = useCallback(async () => {
    if (!selectedBudget || selectedBudget.isFinalized || isFinalizing) {
      return false;
    }

    const controller = new AbortController();
    setIsFinalizing(true);
    setActionError(null);
    try {
      await client.finalizeBudget(selectedBudget.id, controller.signal);
      await reload();
      return true;
    } catch (requestError) {
      setActionError(requestError instanceof Error ? requestError.message : 'The budget could not be finalized.');
      return false;
    } finally {
      setIsFinalizing(false);
    }
  }, [client, isFinalizing, reload, selectedBudget]);

  return {
    actionError,
    budgetedAmount,
    budgets,
    breakdownEntries,
    error,
    filteredItems,
    finalize,
    isFinalizing,
    isLoading,
    isLoadingItems,
    remainingAmount,
    reload,
    search,
    selectedBudget,
    selectedBudgetKey,
    selectedItems,
    setSearch,
    setSelectedBudgetKey: selectBudget,
    setWorkspaceView,
    totalAmount,
    unallocatedItem,
    workspaceView,
  };
}

function budgetKey(budget: Budget): string {
  return `${budget.id}:${monthKey(budget.month)}`;
}

function chooseInitialBudget(budgets: Budget[]): string {
  if (budgets.length === 0) {
    return '';
  }

  const today = new Date();
  const active = budgets.find((budget) => new Date(budget.periodStartDate) <= today && today <= new Date(budget.periodEndDate));
  return budgetKey(active ?? budgets[0]);
}

function isIncomeSystemItem(item: BudgetItem): boolean {
  return item.isSystemGenerated && item.name.toLowerCase().includes('income');
}

export function getBudgetKey(budget: Budget): string {
  return budgetKey(budget);
}

export function getBudgetPeriodLabel(budget: Budget): string {
  return `${formatMonth(budget.month)} · ${formatMonth(budget.periodStartDate)} – ${formatMonth(budget.periodEndDate)}`;
}
