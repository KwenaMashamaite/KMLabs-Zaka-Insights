import { useCallback, useMemo, useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import Svg, { Circle, Line, Polyline, Rect } from 'react-native-svg';
import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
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
  const maximum = rows.reduce((max, row) => Math.max(max, row.spent, mode === 'comparison' ? row.budgeted : 0), 1);
  const y = (value: number) => 110 - 100 * Math.max(0, value) / maximum;
  const width = Math.max(230, chart.length * 58);
  const step = width / Math.max(1, chart.length);
  const center = (index: number) => step * (index + 0.5);

  return (
    <Screen header={<ScreenHeader eyebrow={item.name} title="Spending history" subtitle={'Selected period: ' + formatLongMonth(budget.month)}
      onBack={navigation.goBack} />} refreshControl={refreshControl}>
      <View style={styles.stack}>
        <SegmentedTabs compact label="Spending history view" options={modes} value={mode} onChange={setMode} />
        <LoadBoundary state={state} empty={rows.length === 0} loadingLabel="Loading spending history" failureTitle="Couldn’t load spending history"
          emptyTitle="No recurring spending history" emptyMessage="Periods for this recurring budget item will appear here." onRetry={refresh}>
          <View style={styles.stack}>
            <Panel style={styles.stack}>
              <Text style={[typography.contentHeading, { color: colors.text }]}>{formatCurrency(spent)} total spent</Text>
              <Text style={[typography.body, { color: colors.muted }]}>{formatCurrency(spent / Math.max(1, rows.length))} average per period</Text>
              {mode !== 'periods' ? <>
                <Text style={[typography.caption, { color: colors.muted }]}>{formatCurrency(maximum)} · {mode === 'comparison' ? 'Budget and actual' : 'Actual spending'}</Text>
                <ScrollView horizontal accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
                  <View>
                    <Svg width={width} height={120}>
                      <Line x1={0} x2={width} y1={110} y2={110} stroke={colors.border} />
                      {mode === 'trend' ? <>
                        <Polyline points={chart.map((row, index) => center(index) + ',' + y(row.spent)).join(' ')}
                          stroke={colors.positive} strokeWidth={2} fill="none" />
                        {chart.map((row, index) => <Circle key={row.month} cx={center(index)} cy={y(row.spent)} r={3} fill={colors.positive} />)}
                      </> : chart.map((row, index) => <ViewlessSeries key={row.month} center={center(index)} actual={y(row.spent)}
                        target={mode === 'comparison' ? y(row.budgeted) : undefined} actualColor={colors.positive} targetColor={colors.muted} />)}
                    </Svg>
                    <View style={styles.chartLabels}>{chart.map((row) => <Text key={row.month} numberOfLines={1}
                      style={[typography.caption, { color: colors.muted, width: step, textAlign: 'center' }]}>{row.month}</Text>)}</View>
                  </View>
                </ScrollView>
                {mode === 'comparison' ? <Text style={[typography.caption, { color: colors.text }]}>Budget: first bar · Actual: second bar</Text> : null}
              </> : null}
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

function ViewlessSeries({ center, actual, target, actualColor, targetColor }: {
  center: number; actual: number; target?: number; actualColor: string; targetColor: string;
}) {
  return <>
    {target !== undefined ? <Rect x={center - 18} y={target} width={16} height={110 - target} fill={targetColor} /> : null}
    <Rect x={center - (target === undefined ? 9 : 0)} y={actual} width={16} height={110 - actual} fill={actualColor} />
  </>;
}

const styles = StyleSheet.create({ stack: { gap: spacing.md }, chartLabels: { flexDirection: 'row' } });
