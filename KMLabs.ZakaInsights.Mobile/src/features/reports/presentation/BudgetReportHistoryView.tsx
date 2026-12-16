import { useCallback, useEffect, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { CartesianChart } from '../../../shared/charts/CartesianChart';
import { datePosition } from '../../../shared/charts/chartScale';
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
    <Screen backdrop="home" header={<ScreenHeader eyebrow="Budget reports" title="Budget history" description="Compare planned and actual spending across past budget periods." onBack={onBack} />}
      refreshControl={busy ? undefined : refreshControl}>
      <View style={styles.stack}>
        <SegmentedTabs label="Budget history view" value={mode} onChange={setMode}
          options={[{ value: 'periods', label: 'Periods' }, { value: 'graph', label: 'Graph' }]} />
        <LoadBoundary state={state} loadingLabel="Loading budget history" failureTitle="Couldn’t load budget history"
          empty={!rows.length} emptyTitle="No budget history" emptyMessage="Budget periods will appear here as reports become available." onRetry={refresh}>
          <View style={styles.stack}>
            {mode === 'graph' ? <Panel style={styles.stack}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Actual vs plan</Text>
              <CartesianChart points={chart.map((row) => ({ key: reportHistoryKey(row), label: row.month.slice(0, 7),
                detailLabel: row.periodStartDate.slice(0, 10) + ' to ' + row.periodEndDate.slice(0, 10),
                position: datePosition(row.month, 'month'), values: [row.target, row.spent] }))}
                series={[{ label: 'Target', color: colors.informationText }, { label: 'Spent', color: colors.positive }]}
                unitLabel="Amount (ZAR)" formatValue={(value) => money.format(value)} valueLabel="period values" />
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

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
