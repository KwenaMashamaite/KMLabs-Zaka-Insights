import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { useOnReconnect } from '../../../shared/connectivity/ConnectivityProvider';
import { FinancialDataRow } from '../../../shared/components/FinancialDataRow';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';
import { createTransactionFilter, formatTransactionPeriod, monthKey } from '../../transactions/viewmodels/transactionFormatting';
import type { AuthSession } from '../../auth/models/AuthSession';
import { InsightsOverviewClient, InsightsSnapshot } from '../services/InsightsOverviewClient';
import { financialMovement, financialPosition } from '../viewmodels/insightsOverviewData';

interface InsightsOverviewViewProps {
  session: AuthSession;
  onBack: () => void;
  onOpenBudgets: () => void;
  onOpenSavings: () => void;
  scope?: TransactionFilterState;
  onBreakdown: (filter: TransactionFilterState) => void;
  onFilters: (filter: TransactionFilterState) => void;
  onOpenTransactions: (filter: TransactionFilterState) => void;
  onOpenUploads: () => void;
}

const money = (value: number | null) => value === null ? 'Unavailable'
  : `R${value.toLocaleString('en-ZA', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;

export function InsightsOverviewView({ session, onBack, onOpenBudgets, onOpenSavings, onOpenTransactions, onOpenUploads, scope, onFilters, onBreakdown }: InsightsOverviewViewProps) {
  const { colors } = useAppTheme();
  const [sheet, setSheet] = useState<'status' | 'debt' | 'mode' | 'agent' | null>(null);
  const client = useMemo(() => new InsightsOverviewClient(createAuthenticatedApiHttpClient(session.accessToken)), [session.accessToken]);
  const activeScope = useRef(scope);
  activeScope.current = scope;
  const load = useCallback((signal: AbortSignal, previous: InsightsSnapshot | undefined) => client.load(signal, previous, activeScope.current), [client]);
  const state = useLoadBoundary('financial-insights-overview', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const previousScope = useRef(scope);
  useEffect(() => {
    if (previousScope.current !== scope) {
      previousScope.current = scope;
      void state.refresh();
    }
  }, [scope, state.refresh]);
  const snapshot = state.data;
  useOnReconnect(refresh, !state.failure && (snapshot?.partialFailure?.kind === 'offline' || snapshot?.partialFailure?.kind === 'network'));
  const position = financialPosition(snapshot?.accounts, snapshot?.loans,
    !!snapshot?.unavailable.some((source) => source === 'accounts' || source === 'loans'));
  const movement = financialMovement(snapshot?.summaries);
  const activeGoals = snapshot?.goals?.filter((goal) => goal.status.toLowerCase() === 'in progress').length;
  const budgetStatus = !snapshot?.budget ? 'Unavailable' : !snapshot.budget.active ? 'No active budget' : snapshot.budget.offTrack ? 'Needs attention' : 'On track';
  const savingsStatus = activeGoals === undefined ? 'Unavailable' : activeGoals ? 'In progress' : (position.savings ?? 0) > 0 ? 'Available' : 'No active goals';
  const movementStatus = movement.moneyIn === null || movement.moneyOut === null ? 'Unavailable'
    : movement.moneyIn <= 0 ? movement.moneyOut > 0 ? 'Above income' : 'No activity'
      : movement.moneyOut > movement.moneyIn ? 'Above income' : 'Within income';
  const empty = snapshot?.accounts?.length === 0 && !snapshot.unavailable.length && position.debt === 0 &&
    snapshot.goals?.length === 0 && snapshot.budget?.active === null;
  const period = snapshot?.scope ? formatTransactionPeriod(snapshot.scope, true) : '';

  return (
    <Screen edges={['top', 'left', 'right']} header={<ScreenHeader showBrand title="Insights" description="See your net position and cash flow in one place." onBack={onBack}
      action={<ActionButton label="Overview" icon="chart" variant="secondary" onPress={() => setSheet('mode')} />} />} refreshControl={refreshControl}>
      <LoadBoundary state={state} loadingLabel="Loading financial overview" failureTitle="Couldn’t load financial insights"
        empty={empty} emptyTitle="No financial data yet" emptyMessage="Import statements to build your financial overview."
        emptyActionLabel="Open Uploads" onEmptyAction={onOpenUploads} onRetry={refresh}>
        <View style={styles.stack}>
          {snapshot?.partialFailure && !state.failure ? <ErrorNotice error={snapshot.partialFailure} title="Some sources couldn’t refresh"
            detail="Showing the last available figures where possible. Missing data is marked unavailable."
            busy={state.activity !== 'idle'} onRetry={refresh} /> : null}
          <Panel style={styles.stack}>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Net position</Text>
            <Text style={[typography.display, { color: position.net !== null && position.net < 0 ? colors.error : colors.text }]}>{money(position.net)}</Text>
            <Text style={[typography.body, { color: colors.muted }]}>Available cash and savings, less debt</Text>
            <Metric label="Available cash" value={position.cash} />
            <Metric label="Savings" value={position.savings} />
            <Metric label="Debt" value={position.debt} />
            {position.net === null ? <Text style={[typography.caption, { color: colors.muted }]}>All three figures are needed for a reliable net position.</Text> : null}
          </Panel>
          <Panel style={styles.stack}>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Cash flow · {period}</Text>
            <ActionButton label="Filters and sort" icon="search" variant="secondary"
              onPress={() => onFilters(scope ?? snapshot?.scope ?? createTransactionFilter(monthKey(new Date())))} />
            <Metric label="Money in" value={movement.moneyIn} />
            <Metric label="Money out" value={movement.moneyOut} />
            <Metric label="Net movement" value={movement.net} />
          </Panel>
          <SheetAction icon="chart" label="Category breakdown" hint="Review scoped money in, money out and fees"
            onPress={() => onBreakdown(scope ?? snapshot?.scope ?? createTransactionFilter(monthKey(new Date())))} />
          <SheetAction icon="chart" label="Current financial status" hint="Budget, savings, debt and cash flow"
            onPress={() => setSheet('status')} />
        </View>
      </LoadBoundary>
      <BottomSheet visible={sheet === 'status'} title="Current financial status" onClose={() => setSheet(null)}
        footer={<ActionButton label="Done" variant="secondary" onPress={() => setSheet(null)} />}>
        <View style={styles.stack}>
          <SheetAction icon="budgets" label="Budget status" hint={budgetStatus} onPress={() => { setSheet(null); onOpenBudgets(); }} />
          <SheetAction icon="wallet" label="Savings plan" hint={savingsStatus} onPress={() => { setSheet(null); onOpenSavings(); }} />
          {snapshot?.loans ? <SheetAction icon="bank" label="Debt status" hint={position.debt ? 'Outstanding' : 'Clear'}
            onPress={() => setSheet('debt')} /> : <FeedbackNotice title="Debt status unavailable" tone="info" compact />}
          <SheetAction icon="chart" label="Cash flow" hint={movementStatus} onPress={() => {
            if (snapshot?.scope) { setSheet(null); onOpenTransactions(snapshot.scope); }
          }} />
        </View>
      </BottomSheet>
      <BottomSheet visible={sheet === 'debt'} title="Debt status" onClose={() => setSheet('status')}>
        <View style={styles.stack}>
          <Metric label="Total outstanding" value={position.debt} />
          {snapshot?.loans?.categories.map((item) => <Metric key={item.category} label={item.displayName} value={item.amountOwed} />)}
        </View>
      </BottomSheet>
      <BottomSheet visible={sheet === 'mode'} title="Choose insights view" onClose={() => setSheet(null)}>
        <View style={styles.stack}>
          <SelectablePanel label="Financial overview" description="Current view" selected onPress={() => setSheet(null)} />
          <SheetAction icon="info" label="Agent insights unavailable" hint="View availability information" onPress={() => setSheet('agent')} />
        </View>
      </BottomSheet>
      <BottomSheet visible={sheet === 'agent'} title="Agent insights unavailable" onClose={() => setSheet(null)}
        footer={<ActionButton label="Back to overview" onPress={() => setSheet(null)} />}>
        <FeedbackNotice title="Agent insights aren’t available on mobile" message="The financial overview uses your imported records." tone="info" />
      </BottomSheet>
    </Screen>
  );
}

function Metric({ label, value }: { label: string; value: number | null }) {
  return <FinancialDataRow label={label} value={money(value)} emphasized />;
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
