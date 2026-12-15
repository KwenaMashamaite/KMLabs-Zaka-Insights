import { useCallback, useEffect, useRef, useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import Svg, { Line, Rect } from 'react-native-svg';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { FeedbackNotice, loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { Budget } from '../../budgets/models/Budget';
import type { IBudgetsApiClient } from '../../budgets/services/IBudgetsApiClient';
import type { BudgetReportHistoryRow } from '../models/BudgetReportHistoryRow';
import type { BudgetReportsClient } from '../services/BudgetReportsClient';
import { budgetReportStatus } from '../viewmodels/budgetReportSnapshot';
import { mergeReportHistory, reportHistoryKey } from '../viewmodels/mergeReportHistory';

interface BudgetReportHistoryViewProps {
  client: BudgetReportsClient;
  budgets: Pick<IBudgetsApiClient, 'getBudgets'>;
  onBack: () => void;
  onOpen: (budget: Budget) => void;
}
const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });

export function BudgetReportHistoryView({ client, budgets, onBack, onOpen }: BudgetReportHistoryViewProps) {
  const { colors } = useAppTheme();
  const [mode, setMode] = useState<'periods' | 'graph'>('periods');
  const [busy, setBusy] = useState<string>();
  const [olderFailure, setOlderFailure] = useState<string>();
  const [openFailure, setOpenFailure] = useState<string>();
  const [end, setEnd] = useState(false);
  const flight = useRef<AbortController | null>(null);
  useEffect(() => () => flight.current?.abort(), []);
  const load = useCallback(async (signal: AbortSignal) => mergeReportHistory(undefined, await client.getHistory(0, signal)), [client]);
  const state = useLoadBoundary('budget-report-history', load);
  const refresh = () => { if (!flight.current) { setEnd(false); setOlderFailure(undefined); void state.refresh(); } };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const rows = state.data?.rows ?? [];
  const hasOlder = !!state.data && state.data.offset < state.data.total && !end;
  const chart = [...rows].reverse();
  const max = chart.reduce((value, row) => Math.max(value, row.target, row.spent), 1);
  const plot = Math.max(230, chart.length * 58), step = plot / Math.max(1, chart.length);
  const y = (value: number) => 104 - Math.max(0, value) / max * 94;

  async function older() {
    const baseline = state.data;
    if (!baseline || flight.current || state.activity !== 'idle' || !hasOlder) return;
    const controller = new AbortController();
    flight.current = controller;
    setBusy('older');
    setOlderFailure(undefined);
    try {
      const page = await client.getHistory(baseline.offset, controller.signal);
      if (controller.signal.aborted) return;
      if (!page.history.length) setEnd(true);
      state.updateData((current) => mergeReportHistory(current, page));
    } catch (failure) {
      if (!controller.signal.aborted) setOlderFailure(loadFailureCopy(classifyLoadFailure(failure), true));
    } finally {
      flight.current = null;
      if (!controller.signal.aborted) setBusy(undefined);
    }
  }

  async function open(row: BudgetReportHistoryRow) {
    if (flight.current) return;
    const controller = new AbortController();
    flight.current = controller;
    setBusy(reportHistoryKey(row));
    setOpenFailure(undefined);
    try {
      const actual = (await budgets.getBudgets(controller.signal)).find((item) => item.id === row.budgetId
        && item.month.slice(0, 10) === row.month.slice(0, 10));
      if (!actual) throw new Error('Budget period not found.');
      if (!controller.signal.aborted) onOpen(actual);
    } catch (failure) {
      if (!controller.signal.aborted) setOpenFailure(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      flight.current = null;
      if (!controller.signal.aborted) setBusy(undefined);
    }
  }

  return (
    <Screen backdrop="home" header={<ScreenHeader eyebrow="Budget reports" title="Budget history" subtitle="Compare previous budget periods" onBack={onBack} />}
      refreshControl={busy ? undefined : refreshControl}>
      <View style={styles.stack}>
        <SegmentedTabs label="Budget history view" value={mode} onChange={setMode}
          options={[{ value: 'periods', label: 'Periods' }, { value: 'graph', label: 'Graph' }]} />
        <LoadBoundary state={state} loadingLabel="Loading budget history" failureTitle="Couldn’t load budget history"
          empty={!rows.length} emptyTitle="No budget history" emptyMessage="Budget periods will appear here as reports become available." onRetry={refresh}>
          <View style={styles.stack}>
            {mode === 'graph' ? <Panel style={styles.stack}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Actual vs plan</Text>
              <Text style={[typography.caption, { color: colors.muted }]}>Target: first bar · Spent: second bar</Text>
              <ScrollView horizontal accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
                <View>
                  <Svg height={115} width={plot}>
                    <Line x1={0} x2={plot} y1={104} y2={104} stroke={colors.border} />
                    {chart.map((row, index) => <ReactBars key={reportHistoryKey(row)} x={step * (index + 0.5)} target={y(row.target)}
                      spent={y(row.spent)} targetColor={colors.muted} spentColor={colors.positive} />)}
                  </Svg>
                  <View style={styles.axis}>{chart.map((row) => <Text key={reportHistoryKey(row)}
                    style={[typography.caption, { color: colors.muted, width: step, textAlign: 'center' }]}>{row.month.slice(0, 7)}</Text>)}</View>
                </View>
              </ScrollView>
            </Panel> : null}
            {rows.map((row) => <Panel key={reportHistoryKey(row)} style={styles.stack}>
              <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.text }]}>
                {row.periodStartDate.slice(0, 10)} to {row.periodEndDate.slice(0, 10)}</Text>
              <Text style={[typography.body, { color: colors.text }]}>Target {money.format(row.target)} · Spent {money.format(row.spent)}</Text>
              <Text style={[typography.caption, { color: colors.muted }]}>Variance {money.format(row.variance)} · {row.usagePercent.toLocaleString('en-ZA', { maximumFractionDigits: 1 })}% used · {budgetReportStatus(row.status) ?? 'Status unavailable'}</Text>
              <ActionButton label="Open budget period" variant="secondary" busy={busy === reportHistoryKey(row)} disabled={busy !== undefined} onPress={() => void open(row)} />
            </Panel>)}
            {openFailure ? <FeedbackNotice title="Couldn’t open this budget period" message={openFailure} /> : null}
            {olderFailure ? <FeedbackNotice title="Couldn’t load older periods" message={olderFailure} /> : null}
            {hasOlder ? <ActionButton label={olderFailure ? 'Retry older periods' : 'Load older periods'} variant="secondary"
              busy={busy === 'older'} disabled={busy !== undefined || state.activity !== 'idle'} onPress={() => void older()} /> : null}
          </View>
        </LoadBoundary>
      </View>
    </Screen>
  );
}

function ReactBars({ x, target, spent, targetColor, spentColor }: {
  x: number; target: number; spent: number; targetColor: string; spentColor: string;
}) {
  return <><Rect x={x - 16} y={target} width={14} height={104 - target} fill={targetColor} />
    <Rect x={x} y={spent} width={14} height={104 - spent} fill={spentColor} /></>;
}
const styles = StyleSheet.create({ stack: { gap: spacing.md }, axis: { flexDirection: 'row' } });
