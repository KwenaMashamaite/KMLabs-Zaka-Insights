import { Icon } from 'kmlabs.components.reactnative';
import { useCallback, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { ActivityIndicator, Pressable, StyleSheet, Text, View } from 'react-native';
import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { ChartValuesDisclosure } from '../../../shared/charts/ChartValuesDisclosure';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { Panel } from '../../../shared/components/Panel';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import type { Budget } from '../models/Budget';
import type { BudgetItem } from '../models/BudgetItem';
import type { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { budgetItemSpendingHistory, historyBudgetVariance } from '../viewmodels/recurringBudgetHistory';
import type { SpendingHistoryChart, SpendingHistoryRow } from '../viewmodels/recurringBudgetHistory';
import { canonicalBudgetMonth } from '../viewmodels/budgetPeriodRules';
import { formatCurrency, formatDayMonth, formatLongMonth, formatMonth } from '../viewmodels/budgetFormatting';
import { useOpenBudgetRecord } from '../viewmodels/useOpenBudgetRecord';
import type { BudgetStackParamList } from './BudgetNavigation';
import { BudgetChartSwitch } from './components/BudgetChartSwitch';
import { BudgetHistoryPlot } from './components/BudgetHistoryPlot';

export type BudgetHistoryMode = 'periods' | SpendingHistoryChart;

const views = [{ value: 'list', label: 'List' }, { value: 'charts', label: 'Charts' }] as const;
const charts = [
  { value: 'bars', label: 'Bars', icon: 'bars' },
  { value: 'trend', label: 'Trend', icon: 'line' },
  { value: 'comparison', label: 'Compare', icon: 'bars' },
] as const;
const monthDate = (month: string) => month + '-01T12:00:00Z';
const shortMonthOnly = new Intl.DateTimeFormat('en-ZA', { month: 'short', timeZone: 'UTC' });
const longMonthOnly = new Intl.DateTimeFormat('en-ZA', { month: 'long', timeZone: 'UTC' });
const percent = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 1 });
const shortMonth = (month: string) => shortMonthOnly.format(new Date(monthDate(month)));
const longMonth = (month: string) => longMonthOnly.format(new Date(monthDate(month)));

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
  const track = useSessionInteraction();
  const recordLink = useOpenBudgetRecord();
  const month = canonicalBudgetMonth(budget.month);
  const load = useCallback((signal: AbortSignal) => client.getBudgetItemHistory(item.id, budget.id, month, signal), [client, item.id, budget.id, month]);
  const state = useLoadBoundary(`recurring-history:${budget.id}:${month}:${item.id}`, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const history = useMemo(() => budgetItemSpendingHistory(state.data ?? [], item, month), [item, month, state.data]);
  const [lastChart, setLastChart] = useState<SpendingHistoryChart>(mode === 'periods' ? 'bars' : mode);
  const [expanded, setExpanded] = useState(false);
  const { rows, chronological, totalSpent, averageSpent, variance, peak, trend } = history;
  const latest = rows[0]?.month;
  const first = chronological[0]?.month;
  const periodLabel = !first || !latest ? '' : first === latest ? formatMonth(monthDate(latest))
    : `${first.slice(0, 4) === latest.slice(0, 4) ? shortMonth(first) : formatMonth(monthDate(first))} – ${formatMonth(monthDate(latest))}`;

  function selectChart(chart: SpendingHistoryChart) {
    setLastChart(chart);
    onModeChange(chart);
  }

  function openButtons(row: SpendingHistoryRow) {
    return row.items.map((entry) => {
      const periodId = entry.budgetId;
      if (periodId == null || !entry.budgetMonth) return null;
      const historicalMonth = canonicalBudgetMonth(entry.budgetMonth);
      const dates = entry.fromDate && entry.toDate ? `, ${formatDayMonth(entry.fromDate)} to ${formatDayMonth(entry.toDate)}` : '';
      const busy = recordLink.pending === entry.id;
      return <Pressable key={`${periodId}:${entry.id}`} accessibilityRole="button"
        accessibilityLabel={`Open budget item for ${formatLongMonth(monthDate(row.month))}${dates}`}
        accessibilityState={{ busy, disabled: recordLink.pending !== null }} disabled={recordLink.pending !== null}
        onPress={() => { track(); void recordLink.open(entry.id, async signal => {
          const exact = await client.getBudgetPeriod(periodId, historicalMonth, signal);
          return exact ? () => navigation.push('BudgetItemDetail', { budget: exact, budgetItem: entry }) : null;
        }); }} style={({ pressed }) => [styles.openTarget, pressed && styles.pressed]}>
        <View style={[styles.openIcon, { backgroundColor: colors.informationSurface, borderColor: colors.feedback.info.border }]}>
          {busy ? <ActivityIndicator size="small" color={colors.informationText} /> : <Icon name="eye" size={16} color={colors.informationText} />}
        </View>
      </Pressable>;
    });
  }

  function renderPeriod(row: SpendingHistoryRow) {
    const difference = historyBudgetVariance(row);
    const tone = difference > 0 ? colors.feedback.error : colors.feedback.success;
    const dates = [...new Set(row.items.flatMap(entry => entry.fromDate && entry.toDate
      ? [`${formatDayMonth(entry.fromDate)} – ${formatDayMonth(entry.toDate)}`] : []))];
    return <Panel key={row.month} style={styles.period}>
      <View style={styles.row}>
        <View style={styles.grow}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{formatLongMonth(monthDate(row.month))}</Text>
          {dates.length ? <Text style={[typography.caption, { color: colors.muted }]}>{dates.join(' · ')}</Text> : null}
        </View>
        <View style={styles.actions}>{openButtons(row)}</View>
      </View>
      <View style={[styles.metrics, { borderColor: colors.softBorder }]}>
        {metric('Spent', row.spent)}{metric('Budget', row.budgeted)}
        <Text style={[typography.captionPill, styles.badge, { color: difference === 0 ? colors.muted : tone.foreground,
          backgroundColor: difference === 0 ? colors.surfaceRaised : tone.surface }]}>
          {difference === 0 ? 'On budget' : `${formatCurrency(Math.abs(difference))} ${difference > 0 ? 'over' : 'under'}`}
        </Text>
      </View>
    </Panel>;
  }

  function metric(label: string, value: number, big = false) {
    return <View style={styles.metric}>
      <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
      <Text style={[big ? typography.sectionTitle : typography.segment, styles.money, { color: colors.text }]}>{formatCurrency(value)}</Text>
    </View>;
  }

  function chartInsight() {
    if (mode === 'bars' && peak && rows.length > 1) {
      return `${longMonth(peak.month)} accounted for ${percent.format(peak.share)}% of the total spent.`;
    }
    if (mode === 'trend' && trend) {
      const label = (value: string) => trend.previous.slice(0, 4) === trend.latest.slice(0, 4) ? longMonth(value) : formatMonth(monthDate(value));
      const fromTo = `from ${label(trend.previous)} to ${label(trend.latest)}`;
      return trend.change === 0 ? `Spending was unchanged ${fromTo}.`
        : `Spending ${trend.change > 0 ? 'rose' : 'fell'} by ${formatCurrency(Math.abs(trend.change))}${trend.percent === undefined ? '' : ` (${percent.format(trend.percent)}%)`} ${fromTo}.`;
    }
    if (mode === 'comparison') {
      return variance === 0 ? 'Spending matched the budget across these periods.'
        : `You spent ${formatCurrency(Math.abs(variance))} ${variance > 0 ? 'over' : 'under'} budget ${rows.length === 1 ? 'for this period' : `across ${rows.length} periods`}.`;
    }
    return undefined;
  }

  function detailsRow(row?: SpendingHistoryRow) {
    return <View key={row?.month ?? 'head'} style={[styles.detailsRow, { borderColor: colors.softBorder }]}>
      <Text style={[row ? typography.segment : typography.caption, styles.column, { color: row ? colors.text : colors.muted }]}>
        {row ? formatMonth(monthDate(row.month)) : 'Period'}
      </Text>
      <Text style={[typography.caption, styles.amountColumn, styles.money, { color: row ? colors.text : colors.muted }]}>
        {row ? formatCurrency(row.budgeted) : 'Budget'}
      </Text>
      <Text style={[row ? typography.segment : typography.caption, styles.amountColumn, styles.money, { color: row ? colors.text : colors.muted }]}>
        {row ? formatCurrency(row.spent) : 'Spent'}
      </Text>
      <View style={styles.tableActions}>{row ? openButtons(row) : null}</View>
    </View>;
  }

  const insight = chartInsight();
  return renderWorkspace(<View style={styles.stack}>
    {recordLink.failure ? <FeedbackNotice title={recordLink.failure} /> : null}
    <LoadBoundary state={state} empty={false} loadingLabel="Loading spending history" failureTitle="Couldn’t load spending history"
      emptyTitle="" emptyMessage="" onRetry={refresh}>
      {rows.length === 0 ? <Panel style={styles.empty}>
        <AppArtwork name="calendar" size={44} />
        <Text accessibilityRole="header" style={[typography.contentHeading, styles.center, { color: colors.text }]}>No previous budgets yet</Text>
        <Text style={[typography.body, styles.center, { color: colors.muted }]}>When {item.name} repeats, you’ll see earlier spending here.</Text>
      </Panel> : <View style={styles.stack}>
        <Panel style={styles.period}>
          <View style={styles.row}>
            <View style={styles.label}><AppArtwork name="calendar" size={22} />
              <Text style={[typography.segment, styles.grow, { color: colors.informationText }]}>{periodLabel}</Text></View>
            <Text style={[typography.caption, { color: colors.muted }]}>{rows.length} {rows.length === 1 ? 'budget' : 'budgets'}</Text>
          </View>
          <View style={[styles.metrics, { borderColor: colors.softBorder }]}>
            {metric('Total spent', totalSpent, true)}<View style={[styles.divider, { backgroundColor: colors.softBorder }]} />
            {metric('Average per budget', averageSpent, true)}
          </View>
        </Panel>
        <PanelTabs<'list' | 'charts'> label="Spending history view" level="nested" options={views}
          value={mode === 'periods' ? 'list' : 'charts'} onChange={view => {
            if (view === 'list') onModeChange('periods');
            else selectChart(lastChart);
          }} />
        {mode === 'periods' ? rows.map(renderPeriod) : <Panel style={styles.stack}>
          <View style={styles.chartGroup}>
            <BudgetChartSwitch<SpendingHistoryChart> title="Spending history chart" options={charts} value={mode} onChange={selectChart} />
            {mode !== 'comparison' ? <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Spending by budget</Text> : null}
            <BudgetHistoryPlot rows={chronological} mode={mode} />
          </View>
          {insight ? <View style={styles.insight}><Icon name="info" size={16} color={colors.informationText} />
            <Text style={[typography.caption, styles.grow, { color: colors.text }]}>{insight}</Text></View> : null}
          <ChartValuesDisclosure title="Budget details" expanded={expanded} onToggle={() => setExpanded(value => !value)}>
            {expanded ? <View>{detailsRow()}{rows.map(detailsRow)}</View> : null}
          </ChartValuesDisclosure>
        </Panel>}
      </View>}
    </LoadBoundary>
  </View>, refreshControl);
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  chartGroup: { gap: spacing.xs },
  period: { gap: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  label: { flex: 1, minWidth: 0, flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  grow: { flex: 1, minWidth: 0 },
  metrics: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm, flexDirection: 'row',
    flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  metric: { minWidth: 78, flex: 1, gap: spacing.xs },
  money: { fontVariant: ['tabular-nums'] },
  divider: { width: StyleSheet.hairlineWidth, alignSelf: 'stretch' },
  badge: { borderRadius: radius.round, paddingHorizontal: spacing.sm, paddingVertical: spacing.xs, maxWidth: '100%' },
  actions: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center' },
  openTarget: { width: 44, minHeight: 44, alignItems: 'center', justifyContent: 'center' },
  openIcon: { alignItems: 'center', justifyContent: 'center', width: 30, height: 30, borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.sm },
  pressed: { opacity: 0.75 },
  empty: { alignItems: 'center', paddingVertical: spacing.xl, gap: spacing.sm },
  center: { textAlign: 'center' },
  insight: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
  detailsRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, minHeight: 44, borderTopWidth: StyleSheet.hairlineWidth },
  column: { flex: 1, minWidth: 0 },
  amountColumn: { flex: 1.15, minWidth: 0, textAlign: 'right' },
  tableActions: { width: 44 },
});
