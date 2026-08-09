import { useCallback, useEffect, useMemo, useState } from 'react';
import { BudgetDailySpendPoint } from '../models/BudgetDailySpendPoint';
import { BudgetDetailView } from '../models/BudgetDetailView';
import { BudgetItem } from '../models/BudgetItem';
import { BudgetItemBreakdownEntry } from '../models/BudgetItemBreakdownEntry';
import { BudgetTransaction } from '../models/BudgetTransaction';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { transactionAmount } from './budgetFormatting';

export interface BudgetItemDetailsViewModel {
  actionError: string | null;
  breakdownEntries: BudgetItemBreakdownEntry[];
  dailySpendPoints: BudgetDailySpendPoint[];
  detailView: BudgetDetailView;
  error: string | null;
  isDeleting: boolean;
  isLoading: boolean;
  isRulesVisible: boolean;
  reload: () => Promise<void>;
  setDetailView: (value: BudgetDetailView) => void;
  setRulesVisible: (value: boolean) => void;
  totalSpend: number;
  transactions: BudgetTransaction[];
  deleteItem: () => Promise<boolean>;
}

export function useBudgetItemDetailsViewModel(client: IBudgetsApiClient, budgetItem: BudgetItem): BudgetItemDetailsViewModel {
  const [transactions, setTransactions] = useState<BudgetTransaction[]>([]);
  const [detailView, setDetailView] = useState<BudgetDetailView>('transactions');
  const [isRulesVisible, setRulesVisible] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [isDeleting, setIsDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const reload = useCallback(async () => {
    const controller = new AbortController();
    setIsLoading(true);
    setError(null);
    try {
      setTransactions(await client.getBudgetItemTransactions(budgetItem.id, controller.signal));
    } catch (requestError) {
      if (requestError instanceof Error && requestError.name === 'AbortError') {
        return;
      }
      setTransactions([]);
      setError(requestError instanceof Error ? requestError.message : 'Budget transactions could not be loaded.');
    } finally {
      setIsLoading(false);
    }
  }, [budgetItem.id, client]);

  useEffect(() => {
    void reload();
  }, [reload]);

  const totalSpend = useMemo(() => transactions.reduce((total, transaction) => total + transactionAmount(transaction.amount), 0), [transactions]);

  const dailySpendPoints = useMemo(() => {
    const grouped = new Map<string, number>();
    transactions.forEach((transaction) => {
      const key = new Date(transaction.date).toISOString().slice(0, 10);
      grouped.set(key, (grouped.get(key) ?? 0) + transactionAmount(transaction.amount));
    });
    return Array.from(grouped.entries())
      .sort(([left], [right]) => left.localeCompare(right))
      .map(([date, amount]) => ({ amount, date }));
  }, [transactions]);

  const breakdownEntries = useMemo(() => {
    const grouped = new Map<string, BudgetItemBreakdownEntry>();
    transactions.forEach((transaction) => {
      const name = transaction.name?.trim() || transaction.category?.trim() || 'Uncategorised';
      const current = grouped.get(name) ?? { amount: 0, name, transactionCount: 0 };
      current.amount += transactionAmount(transaction.amount);
      current.transactionCount += 1;
      grouped.set(name, current);
    });
    return Array.from(grouped.values()).sort((left, right) => right.amount - left.amount);
  }, [transactions]);

  const deleteItem = useCallback(async () => {
    if (isDeleting || budgetItem.isSystemGenerated) {
      return false;
    }

    const controller = new AbortController();
    setIsDeleting(true);
    setActionError(null);
    try {
      await client.deleteBudgetItem(budgetItem.id, controller.signal);
      return true;
    } catch (requestError) {
      setActionError(requestError instanceof Error ? requestError.message : 'The budget item could not be removed.');
      return false;
    } finally {
      setIsDeleting(false);
    }
  }, [budgetItem.id, budgetItem.isSystemGenerated, client, isDeleting]);

  return {
    actionError,
    breakdownEntries,
    dailySpendPoints,
    deleteItem,
    detailView,
    error,
    isDeleting,
    isLoading,
    isRulesVisible,
    reload,
    setDetailView,
    setRulesVisible,
    totalSpend,
    transactions,
  };
}
