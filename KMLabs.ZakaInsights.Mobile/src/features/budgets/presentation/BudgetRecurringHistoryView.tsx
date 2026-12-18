import { useCallback, useMemo } from 'react';
import type { ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { CartesianChart } from '../../../shared/charts/CartesianChart';
import { datePosition } from '../../../shared/charts/chartScale';
import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { Budget } from '../models/Budget';
import { canonicalBudgetMonth } from '../viewmodels/budgetPeriodRules';
import { useOpenBudgetRecord } from '../viewmodels/useOpenBudgetRecord';
import type { BudgetItem } from '../models/BudgetItem';
import type { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatCurrency, formatDayMonth, formatLongMonth } from '../viewmodels/budgetFormatting';
import { recurringBudgetHistory } from '../viewmodels/recurringBudgetHistory';
import type { BudgetStackParamList } from './BudgetNavigation';

export type BudgetHistoryMode = 'periods' | 'bars' | 'trend' | 'comparison';
const modes: { value: BudgetHistoryMode; label: string }[] = [
  { value: 'periods', label: 'Periods' }, { value: 'bars', label: 'Bars' },
  { value: 'trend', label: 'Trend' }, { value: 'comparison', label: 'Budget vs actual' },
];

interface BudgetRecurringHistoryContentProps {
  client: IBudgetsApiClient;
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'BudgetItemDetail'>;
  budget: Budget;
  item: BudgetItem;
  mode: BudgetHistoryMode;
  onModeChange: (value: BudgetHistoryMode) => void;
  renderWorkspace: (content: ReactNode, refreshControl: ReturnType<typeof useLoadRefreshControl>) => ReactNode;
}

export function BudgetRecurringHistoryContent({ client, navigation, budget, item, mode, onModeChange, renderWorkspace }: BudgetRecurringHistoryContentProps) {
  const { colors } = useAppTheme();
  const recordLink = useOpenBudgetRecord();
  const month = canonicalBudgetMonth(budget.month);
  const load = useCallback((signal: AbortSignal) => client.getBudgetItemHistory(item.id, budget.id, month, signal), [client, item.id, budget.id, month]);
  const state = useLoadBoundary(`recurring-history:${budget.id}:${month}:${item.id}`, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const rows = useMemo(() => recurringBudgetHistory(state.data ?? [], item), [item, state.data]);
  const spent = rows.reduce((sum, row) => sum + Math.round(row.spent * 100), 0) / 100;
  const chart = [...rows].reverse();

  return renderWorkspace(
    <View style={styles.stack}>
      <PanelTabs label="Spending history view" level="nested" options={modes} value={mode} onChange={onModeChange} />
      {recordLink.failure ? <FeedbackNotice title={recordLink.failure} /> : null}
      <LoadBoundary state={state} empty={rows.length === 0} loadingLabel="Loading spending history" failureTitle="Couldn’t load spending history"
        emptyTitle="No recurring spending history" emptyMessage="Periods for this recurring budget item will appear here." onRetry={refresh}>
        <View style={styles.stack}>
          <Panel style={styles.stack}>
            <Text style={[typography.contentHeading, { color: colors.text }]}>{formatCurrency(spent)} total spent</Text>
            <Text style={[typography.body, { color: colors.muted }]}>{formatCurrency(spent / Math.max(1, rows.length))} average per period</Text>
            {mode !== 'periods' ? <CartesianChart
              points={chart.map((row) => ({ key: row.month, label: row.month, position: datePosition(row.month, 'month'),
                values: mode === 'comparison' ? [row.budgeted, row.spent] : [row.spent] }))}
              series={mode === 'comparison'
                ? [{ label: 'Budget', color: colors.informationText }, { label: 'Actual spend', color: colors.positive }]
                : [{ label: 'Actual spend', color: colors.positive, kind: mode === 'trend' ? 'line' : 'bar' }]}
              unitLabel="Amount (ZAR)" formatValue={formatCurrency} valueLabel="period values" /> : null}
          </Panel>
          {rows.map((row) => <Panel key={row.month} style={styles.stack}>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{formatLongMonth(row.month + '-01T12:00:00Z')}</Text>
            <Text style={[typography.body, { color: colors.text }]}>Spent {formatCurrency(row.spent)} · Budget {formatCurrency(row.budgeted)}</Text>
            {row.items.map((historyItem) => {
              const periodId = historyItem.budgetId;
              if (periodId == null || !historyItem.budgetMonth) return null;
              const historicalMonth = canonicalBudgetMonth(historyItem.budgetMonth);
              const label = historyItem.fromDate && historyItem.toDate
                ? `Open ${formatDayMonth(historyItem.fromDate)} – ${formatDayMonth(historyItem.toDate)}`
                : `Open ${formatLongMonth(historicalMonth + 'T12:00:00Z')}`;
              return <ActionButton key={historyItem.id} label={label} variant="secondary"
                busy={recordLink.pending === historyItem.id} disabled={recordLink.pending !== null}
                onPress={() => { void recordLink.open(historyItem.id, async signal => {
                  const exact = await client.getBudgetPeriod(periodId, historicalMonth, signal);
                  return exact ? () => navigation.push('BudgetItemDetail', { budget: exact, budgetItem: historyItem }) : null;
                }); }} />;
            })}
          </Panel>)}
        </View>
      </LoadBoundary>
    </View>, refreshControl,
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
