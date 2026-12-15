import { useCallback } from 'react';
import { SheetAction } from '../../../shared/components/SheetAction';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { Budget } from '../models/Budget';
import { BudgetItem } from '../models/BudgetItem';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatCurrency, formatLongMonth, monthInputDate, monthKey } from '../viewmodels/budgetFormatting';
import { isOtherIncome, isUnallocated } from '../viewmodels/budgetWorkspaceData';

export function ManagedBudgetItemsView({ budget, client, onBack, onOpen }: { budget: Budget; client: IBudgetsApiClient; onBack: () => void; onOpen: (item: BudgetItem) => void }) {
  const load = useCallback(async (signal: AbortSignal) => (await client.getBudgetItems(monthInputDate(budget.month), undefined, signal))
    .filter((item) => item.isSystemGenerated && !item.isComponent && item.budgetId === budget.id && monthKey(item.budgetMonth ?? '') === monthKey(budget.month)),
  [budget.id, budget.month, client]);
  const state = useLoadBoundary(`managed-budget-items:${budget.id}:${budget.month}`, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  return (
    <Screen header={<ScreenHeader title="Managed budget items" eyebrow="Budgets" subtitle={formatLongMonth(budget.month)} onBack={onBack} />}
      refreshControl={refreshControl}>
      <FeedbackNotice title="Managed automatically" message="These items are not editable." tone="info" compact />
      <LoadBoundary state={state} loadingLabel="Loading managed items" failureTitle="Couldn’t load managed items"
        empty={state.data?.length === 0} emptyTitle="No managed items" emptyMessage="There are no system-managed items for this period." onRetry={refresh}>
        {state.data?.map((item) => (
          <SheetAction key={item.id} icon={isOtherIncome(item) ? 'wallet' : 'receipt'}
            label={`${item.name} · ${formatCurrency(item.spentAmount)}`}
            hint={isOtherIncome(item) ? 'Income outside salary' : isUnallocated(item) ? 'Transactions outside a budget item' : 'Managed automatically'}
            onPress={() => onOpen(item)} />
        ))}
      </LoadBoundary>
    </Screen>
  );
}
