import { useCallback, useMemo, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { CartesianChart } from '../../../shared/charts/CartesianChart';
import { datePosition } from '../../../shared/charts/chartScale';
import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { Budget } from '../models/Budget';
import type { BudgetItem } from '../models/BudgetItem';
import type { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatCurrency, formatDayMonth, formatLongMonth } from '../viewmodels/budgetFormatting';
import { recurringBudgetHistory } from '../viewmodels/recurringBudgetHistory';
import type { BudgetStackParamList } from './BudgetNavigation';
import { BudgetItemIcon } from './components/BudgetItemIcon';

type HistoryMode = 'periods' | 'bars' | 'trend' | 'comparison';
const modes: { value: HistoryMode; label: string }[] = [
  { value: 'periods', label: 'Periods' }, { value: 'bars', label: 'Bars' },
  { value: 'trend', label: 'Trend' }, { value: 'comparison', label: 'Budget vs actual' },
];

interface BudgetRecurringHistoryViewProps {
  client: IBudgetsApiClient;
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'RecurringHistory'>;
  budget: Budget;
  item: BudgetItem;
}

export function BudgetRecurringHistoryView({ client, navigation, budget, item }: BudgetRecurringHistoryViewProps) {
  const { colors } = useAppTheme();
  const [mode, setMode] = useState<HistoryMode>('periods');
  const load = useCallback(async (signal: AbortSignal) => {
    const [budgets, history] = await Promise.all([client.getBudgets(signal), client.getBudgetItems(undefined, item.name, signal)]);
    return { budgets, history };
  }, [client, item.name]);
  const state = useLoadBoundary('recurring-history:' + item.id, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const rows = useMemo(() => recurringBudgetHistory(state.data?.history ?? [], item), [item, state.data]);
  const spent = rows.reduce((sum, row) => sum + Math.round(row.spent * 100), 0) / 100;
  const chart = [...rows].reverse();

  return (
    <Screen header={<ScreenHeader eyebrow={item.name} title="Spending history" description="Compare spending on this recurring item across periods." subtitle={'Selected period: ' + formatLongMonth(budget.month)}
      titleAction={<BudgetItemIcon icon={item.icon} size={48} />} onBack={navigation.goBack} />} refreshControl={refreshControl}>
      <View style={styles.stack}>
        <PanelTabs label="Spending history view" options={modes} value={mode} onChange={setMode} />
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
                const exact = state.data?.budgets.find(({ id }) => id === historyItem.budgetId);
                return exact ? <ActionButton key={historyItem.id}
                  label={'Open ' + formatDayMonth(exact.periodStartDate) + ' – ' + formatDayMonth(exact.periodEndDate)}
                  variant="secondary" onPress={() => navigation.push('BudgetItemDetail', { budget: exact, budgetItem: historyItem })} /> : null;
              })}
            </Panel>)}
          </View>
        </LoadBoundary>
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
