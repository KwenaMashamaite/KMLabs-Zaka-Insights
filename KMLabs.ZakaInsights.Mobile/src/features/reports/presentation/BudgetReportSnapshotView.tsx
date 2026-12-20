import { EmptyState } from '../../../shared/feedback/EmptyState';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { ChartTrack } from '../../../shared/charts/ChartTrack';
import { useCallback, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { BudgetHealthAnalysis } from './BudgetHealthAnalysis';
import { useBudgetReportHistory } from './BudgetReportHistoryView';
import { SelectField } from '../../../shared/components/SelectField';
import { SheetAction } from '../../../shared/components/SheetAction';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { FeedbackNotice, loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { Budget } from '../../budgets/models/Budget';
import type { BudgetItem } from '../../budgets/models/BudgetItem';
import type { IBudgetsApiClient } from '../../budgets/services/IBudgetsApiClient';
import type { ReportPeriod } from '../models/ReportPeriod';
import type { BudgetReportsClient } from '../services/BudgetReportsClient';
import { budgetReportSnapshot } from '../viewmodels/budgetReportSnapshot';

interface BudgetReportSnapshotViewProps {
  client: BudgetReportsClient;
  budgets: Pick<IBudgetsApiClient, 'getBudgetPeriod' | 'getBudgetItem'>;
  onBack?: () => void;
  onOpenBudget: (budget: Budget, item?: BudgetItem) => void;
}

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
const month = new Intl.DateTimeFormat('en-ZA', { month: 'long', year: 'numeric', timeZone: 'UTC' });
const monthLabel = (date: string) => month.format(new Date(date.slice(0, 7) + '-01T12:00:00Z'));
const periodLabel = ({ periodStartDate, periodEndDate }: ReportPeriod) => periodStartDate.slice(0, 10) + ' to ' + periodEndDate.slice(0, 10);

export function BudgetReportSnapshotView({ client, budgets, onBack, onOpenBudget }: BudgetReportSnapshotViewProps) {
  const { colors } = useAppTheme();
  const [mode, setMode] = useWorkspacePosition<'snapshot' | 'analysis' | 'history'>('reportPanel', 'snapshot');
  const [visitedHistory, setVisitedHistory] = useState(mode === 'history');
  const history = useBudgetReportHistory({ client, budgets, enabled: visitedHistory, active: mode === 'history', onOpen: onOpenBudget });
  const [restoredPeriod, rememberPeriod] = useWorkspacePosition<Pick<ReportPeriod, 'id' | 'month'> | undefined>('reportPeriod', undefined);
  const requested = useRef(restoredPeriod);
  const [picker, setPicker] = useState<'month' | 'period'>();
  const [pendingMonth, setPendingMonth] = useState<string>();
  const [opening, setOpening] = useState<number | 'budget'>();
  const locking = useRef(false);
  const [openError, setOpenError] = useState<string>();
  const load = useCallback((signal: AbortSignal) => client.getSnapshot(requested.current, signal), [client]);
  const state = useLoadBoundary('budget-report-snapshot', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const periods = state.data?.periods ?? [];
  const selected = periods.find((row) => row.id === state.data?.selectedPeriodId
    && row.month.slice(0, 10) === state.data.selectedPeriodMonth?.slice(0, 10));
  const months = [...new Set(periods.map((row) => row.month.slice(0, 7)))].sort().reverse();
  const effectiveMonth = pendingMonth ?? selected?.month.slice(0, 7);
  const visiblePeriods = periods.filter((row) => !effectiveMonth || row.month.slice(0, 7) === effectiveMonth);
  const now = new Date();
  const today = [now.getFullYear(), String(now.getMonth() + 1).padStart(2, '0'), String(now.getDate()).padStart(2, '0')].join('-');
  const currentPeriod = !!selected && selected.periodStartDate.slice(0, 10) <= today && today <= selected.periodEndDate.slice(0, 10);
  const summary = budgetReportSnapshot(state.data?.selectedPeriodItems ?? [], currentPeriod);

  function choose(row: ReportPeriod) {
    if (state.activity !== 'idle') return;
    requested.current = { id: row.id, month: row.month };
    rememberPeriod(requested.current);
    setPicker(undefined);
    setPendingMonth(undefined);
    setOpenError(undefined);
    refresh();
  }

  async function openBudget(itemId?: number) {
    if (!selected || locking.current || state.activity !== 'idle') return;
    locking.current = true;
    setOpening(itemId ?? 'budget');
    setOpenError(undefined);
    try {
      const signal = new AbortController().signal;
      const period = selected.month.slice(0, 10);
      const exact = await budgets.getBudgetPeriod(selected.id, period, signal);
      const item = exact && itemId != null ? await budgets.getBudgetItem(itemId, selected.id, period, signal) : undefined;
      if (!exact || (itemId != null && !item)) throw new Error('Budget unavailable.');
      onOpenBudget(exact, item ?? undefined);
    } catch (failure) {
      setOpenError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      locking.current = false;
      setOpening(undefined);
    }
  }

  return (
    <Screen backdrop="home" header={<ScreenHeader title="Budget reports" description="Review planned and actual spending for the selected month." onBack={onBack} />}
      refreshControl={mode === 'history' ? history.refreshControl : refreshControl}>
      <View style={styles.stack}>
        <PanelTabs label="Budget report view" value={mode} onChange={(next) => {
          if (next === 'history') setVisitedHistory(true);
          setMode(next);
        }} options={[{ value: 'snapshot', label: 'Snapshot' }, { value: 'analysis', label: 'Analysis' }, { value: 'history', label: 'History' }]} />
        {mode === 'history' ? history.content : null}
        <View style={[styles.stack, mode === 'history' && styles.hidden]}>
        <SelectField label="Report month" value={selected ? monthLabel(selected.month) : 'No report month'} expanded={picker === 'month'}
          disabled={!months.length || state.activity !== 'idle' || opening !== undefined} onPress={() => setPicker('month')} />
        <SelectField label="Salary period" value={selected ? periodLabel(selected) : 'No salary period'} expanded={picker === 'period'}
          disabled={!periods.length || state.activity !== 'idle' || opening !== undefined}
          onPress={() => { setPendingMonth(undefined); setPicker('period'); }} />
        <LoadBoundary state={state} loadingLabel="Loading budget report" failureTitle="Couldn’t load budget report" empty={!selected}
          emptyTitle="No budget periods" emptyMessage="Create a budget period to see its report here." onRetry={refresh}>
          <View style={styles.stack}>
            {!state.data?.selectedPeriodItems.length ? <EmptyState icon="receipt" title="No report activity"
              message="This budget period has no reportable budget items yet." /> : <>
              <View style={mode === 'analysis' ? undefined : styles.hidden}>
              <BudgetHealthAnalysis currentPeriod={currentPeriod} rows={state.data.selectedPeriodItems} opening={opening} openError={openError}
                canOpen={opening === undefined && state.activity === 'idle'} onOpen={(id) => void openBudget(id)} />
              </View>
              <View style={[styles.stack, mode === 'snapshot' ? undefined : styles.hidden]}>
              <Panel style={styles.stack}>
                <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{summary.health ?? 'Budget usage'}</Text>
                {[
                  ['Target', money.format(summary.target)], ['Spent', money.format(summary.spent)], ['Variance', money.format(summary.variance)],
                  ['Usage', summary.usage.toLocaleString('en-ZA', { maximumFractionDigits: 1 }) + '%'],
                ].map(([label, value]) => <View key={label} style={styles.row}>
                  <Text style={[typography.body, { color: colors.muted }]}>{label}</Text>
                  <Text style={[typography.compactLabel, { color: colors.text }]}>{value}</Text>
                </View>)}
                {summary.target > 0 ? <ChartTrack percent={summary.usage}
                  color={summary.usage > 100 ? colors.error : colors.positive} /> : null}
              </Panel>
              {summary.priority.length ? <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Priority items</Text> : null}
              {summary.priority.map((item) => <Panel key={item.budgetItemId} style={styles.stack}>
                <Text style={[typography.contentHeading, { color: colors.text }]}>{item.name}</Text>
                <Text style={[typography.body, { color: colors.muted }]}>{money.format(item.spent)} spent · {money.format(item.target)} target</Text>
                <Text style={[typography.caption, { color: colors.muted }]}>{money.format(item.variance)} variance · {item.usagePercent.toLocaleString('en-ZA', { maximumFractionDigits: 1 })}% used</Text>
                <ActionButton label="Open budget item" variant="secondary" busy={opening === item.budgetItemId}
                  disabled={opening !== undefined || state.activity !== 'idle'} onPress={() => void openBudget(item.budgetItemId)} />
              </Panel>)}
              </View>
            </>}
            {selected ? <ActionButton label="Open this budget period" variant="secondary" busy={opening === 'budget'}
              disabled={opening !== undefined || state.activity !== 'idle'} onPress={() => void openBudget()} /> : null}
            {openError ? <FeedbackNotice title="Couldn’t open the budget" message={openError} /> : null}
          </View>
        </LoadBoundary>
        </View>
      </View>
      {picker ? <BottomSheet visible title={picker === 'month' ? 'Select report month' : 'Choose salary period'} onClose={() => setPicker(undefined)}>
        {picker === 'month' ? months.map((key) => {
          const inMonth = periods.filter((row) => row.month.slice(0, 7) === key);
          return inMonth.length === 1
            ? <SelectablePanel key={key} label={monthLabel(key)} selected={key === effectiveMonth} onPress={() => choose(inMonth[0])} />
            : <SheetAction key={key} icon="receipt" label={monthLabel(key)} hint="Choose a salary period"
                onPress={() => { setPendingMonth(key); setPicker('period'); }} />;
        }) : visiblePeriods.map((row) => <SelectablePanel key={row.id + ':' + row.month} label={periodLabel(row)}
          description={monthLabel(row.month)} selected={row.id === selected?.id && row.month === selected?.month} onPress={() => choose(row)} />)}
      </BottomSheet> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  hidden: { display: 'none' },
  stack: { gap: spacing.md }, row: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, justifyContent: 'space-between' },
});
