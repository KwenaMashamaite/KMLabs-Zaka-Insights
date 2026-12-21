import { useCallback } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import type { Budget } from '../models/Budget';
import type { BudgetItem } from '../models/BudgetItem';
import type { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { loadBudgetItemSetup } from './budgetItemSetupData';
import { canonicalBudgetMonth } from './budgetPeriodRules';

export function useBudgetItemSetup(budgets: IBudgetsApiClient, transactions: ITransactionsApiClient,
  period: Budget, item: BudgetItem, enabled: boolean) {
  const month = canonicalBudgetMonth(period.month);
  const groupId = item.transactionCategoryId;
  const includeIcons = Boolean(item.parentBudgetItemId || item.components.length);
  const load = useCallback((signal: AbortSignal) => loadBudgetItemSetup(
    budgets, transactions, period.id, month, groupId, includeIcons, signal,
  ), [budgets, transactions, period.id, month, groupId, includeIcons]);
  return useLoadBoundary(JSON.stringify(['budget-setup', period.id, month, item.id, groupId, includeIcons]), load,
    enabled && Boolean(groupId || includeIcons));
}
