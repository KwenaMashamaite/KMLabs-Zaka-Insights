import { useCallback } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { Budget } from '../models/Budget';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatCurrency, formatLongMonth, monthInputDate, monthKey } from '../viewmodels/budgetFormatting';
import { isOtherIncome, isUnallocated } from '../viewmodels/budgetWorkspaceData';

export function ManagedBudgetItemsView({ budget, client, onBack }: { budget: Budget; client: IBudgetsApiClient; onBack: () => void }) {
  const { colors } = useAppTheme();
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
          <Panel key={item.id} style={styles.row}>
            <View style={styles.copy}>
              <Text style={[typography.contentHeading, { color: colors.text }]}>{item.name}</Text>
              {isOtherIncome(item) || isUnallocated(item) ? (
                <Text style={[typography.caption, { color: colors.muted }]}>
                  {isOtherIncome(item) ? 'Income outside salary' : 'Transactions outside a budget item'}
                </Text>
              ) : null}
            </View>
            <Text style={[typography.body, { color: colors.text }]}>{formatCurrency(item.spentAmount)}</Text>
          </Panel>
        ))}
      </LoadBoundary>
    </Screen>
  );
}

const styles = StyleSheet.create({ row: { flexDirection: 'row', gap: spacing.sm }, copy: { flex: 1, gap: spacing.xs } });
