import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { toAppError } from '../../../shared/errors/errors';
import type { AppError } from '../../../shared/errors/AppError';
import { FinancialDataRow } from '../../../shared/components/FinancialDataRow';
import { ListActionRow } from '../../../shared/components/ListActionRow';
import { ChartProgress } from '../../../shared/charts/ChartTrack';
import { SavingsAllocationSheet } from './SavingsAllocationSheet';
import { SavingsMonthlyTargets } from './SavingsMonthlyTargets';
import { usePreventRemove } from '@react-navigation/native';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { canCloseSavingsGoal } from '../viewmodels/closeSavingsGoal';
import { useCallback, useRef, useState, type ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { isEditableGoal } from '../viewmodels/savingsGoalDraft';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { SavingsAccountTrigger } from './SavingsAccountControls';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { SavingsGoal } from '../models/SavingsGoal';
import { ISavingsApiClient } from '../services/ISavingsApiClient';
import { savingsAccountKey, savingsAccountLabel } from '../viewmodels/savingsBalances';
import { filterSavingsGoals } from '../viewmodels/savingsGoalScope';
import { SavingsAccountSheet } from './SavingsAccountSheet';

const money = (amount: number) => `R${amount.toLocaleString('en-ZA', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
const date = (value: string) => new Date(value).toLocaleDateString('en-ZA', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });

export function SavingsGoalsView({ client, accountKey, onAccountChange, workspaceTabs, onOpen, onCreate, onBack }: {
  client: ISavingsApiClient; accountKey: string | null; onAccountChange: (key: string | null) => void; workspaceTabs: ReactNode; onCreate: (key: string | null) => void; onOpen: (id: number, accountKey: string | null) => void; onBack?: () => void;
}) {
  const { colors } = useAppTheme();
  const [search, setSearch] = useState('');
  const [picker, setPicker] = useState(false);
  const load = useCallback(async (signal: AbortSignal) => {
    const [accounts, goals] = await Promise.all([client.getAccounts(signal), client.getGoals(signal)]);
    return { accounts, goals };
  }, [client]);
  const state = useLoadBoundary('savings-goals', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const accounts = state.data?.accounts ?? [];
  const account = accounts.find((item) => savingsAccountKey(item) === accountKey);
  const rows = filterSavingsGoals(state.data?.goals ?? [], accounts, accountKey, search);
  return (
    <Screen header={<ScreenHeader title="Savings goals" description="Find goals and see how close you are to each target." eyebrow="Savings" onBack={onBack}
      titleAction={accounts.length ? <ActionButton label="Add goal" icon="plus" onPress={() => onCreate(accountKey)} /> : undefined} />} refreshControl={refreshControl}>
      {workspaceTabs}
      <View style={styles.stack}>
        <SavingsAccountTrigger account={account} value={account ? `${savingsAccountLabel(account)} · •••• ${account.accountNumber.slice(-4)}`
          : accountKey ? 'Selected account unavailable' : 'All savings accounts'}
          onPress={() => setPicker(true)} expanded={picker} disabled={!accounts.length} />
        <SearchField placeholder="Search savings goals" value={search} onChangeText={setSearch} />
        <LoadBoundary state={state} loadingLabel="Loading savings goals" failureTitle="Couldn’t load savings goals" empty={!rows.length}
          emptyTitle={search.trim() ? 'No matching goals' : 'No savings goals'}
          emptyMessage={search.trim() ? 'Try another search.' : 'There are no goals for the selected eligible accounts.'} onRetry={refresh}>
          {rows.map((goal) => (
            <View key={goal.id} style={styles.row}>
              <SheetAction icon="budgets" label={goal.name}
                hint={`${goal.status} · ${money(goal.savedAmount)} of ${money(goal.targetAmount)} · Due ${date(goal.targetDate)}`}
                onPress={() => onOpen(goal.id, accountKey)} />
              <Progress goal={goal} />
            </View>
          ))}
        </LoadBoundary>
        {accountKey && !account && state.data ? <Text style={[typography.body, { color: colors.muted }]}>Choose another account to change the scope.</Text> : null}
      </View>
      <SavingsAccountSheet accounts={accounts} selectedKey={accountKey} visible={picker} onClose={() => setPicker(false)} onSelect={onAccountChange} />
    </Screen>
  );
}

export function SavingsGoalDetailView({ client, id, accountKey, linkedTargetId, onEdit, onBack }: {
  client: ISavingsApiClient; id: number; accountKey: string | null; linkedTargetId?: number; onEdit: (goal: SavingsGoal) => void; onBack: () => void;
}) {
  const { colors } = useAppTheme();
  const load = useCallback(async (signal: AbortSignal) => {
    const [accounts, goals] = await Promise.all([client.getAccounts(signal), client.getGoals(signal)]);
    const goal = filterSavingsGoals(goals, accounts, accountKey, '').find((item) => item.id === id);
    return goal && (linkedTargetId === undefined || goal.targets.some(target => target.id === linkedTargetId)) ? goal : null;
  }, [accountKey, client, id, linkedTargetId]);
  const state = useLoadBoundary(`savings-goal:${id}:${accountKey ?? 'all'}`, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const goal = state.data;
  const [confirm, setConfirm] = useState(false);
  const [closing, setClosing] = useState(false);
  const [failure, setFailure] = useState<AppError>();
  const [allocation, setAllocation] = useState<{ targetId?: number }>();
  const [allocationSaved, setAllocationSaved] = useState<string>();
  const [closed, setClosed] = useState(false);
  const flight = useRef(false);
  usePreventRemove(closing, () => {});

  async function closeGoal() {
    if (!goal || !canCloseSavingsGoal(goal) || flight.current) return;
    flight.current = true;
    setClosing(true);
    setFailure(undefined);
    try {
      const result = await client.closeGoal(goal, new AbortController().signal);
      state.updateData(() => result);
      setConfirm(false);
      setClosed(true);
    } catch (cause) {
      setFailure(toAppError(cause));
    } finally {
      setClosing(false);
      flight.current = false;
    }
  }

  return (
    <Screen header={<ScreenHeader title={goal?.name ?? 'Savings goal'} eyebrow="Savings"
      description={goal && isEditableGoal(goal) ? 'Track progress and allocate savings to monthly targets.' : 'Review this goal’s progress and monthly targets.'} subtitle={goal?.accountName} onBack={closing ? undefined : onBack} />}
      refreshControl={closing ? undefined : refreshControl}>
      <LoadBoundary state={state} loadingLabel="Loading this savings goal" failureTitle="Couldn’t load this goal"
        empty={goal === null} emptyTitle="Savings goal unavailable" emptyMessage="This goal is no longer available in the selected account scope." onRetry={refresh}>
        {goal ? <View style={styles.stack}>
          {closed ? <FeedbackNotice title="Savings goal closed" message="The goal is complete and is now read-only." tone="success" /> : null}
          {canCloseSavingsGoal(goal) ? <FeedbackNotice title="Goal amount reached" message="You can close this goal when you’re ready." tone="info" /> : null}
          <Panel style={styles.stack}>
            <Text style={[typography.compactLabel, { color: colors.muted }]}>{goal.status}</Text>
            <Text accessibilityRole="header" style={[typography.sectionTitle, { color: colors.text }]}>{money(goal.savedAmount)} saved</Text>
            <Progress goal={goal} />
            <Text style={[typography.body, { color: colors.text }]}>Target · {money(goal.targetAmount)} by {date(goal.targetDate)}</Text>
            <Text style={[typography.body, { color: colors.muted }]}>Started {date(goal.startDate)}{goal.completedAtUtc ? ` · Closed ${date(goal.completedAtUtc)}` : ''}</Text>
          </Panel>
          {(isEditableGoal(goal) || canCloseSavingsGoal(goal)) ? <ListActionRow>
            {isEditableGoal(goal) ? <ActionButton label="Edit goal" icon="edit" variant="secondary" disabled={closing} onPress={() => onEdit(goal)} /> : null}
            {canCloseSavingsGoal(goal) ? <ActionButton label="Close goal" icon="check" disabled={closing}
              onPress={() => { setFailure(undefined); setConfirm(true); }} /> : null}
          </ListActionRow> : null}
          <Panel style={styles.stack}>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Balances and allocation</Text>
            <View>
              <FinancialDataRow label="Opening balance" value={money(goal.openingBalance)} separator={false} />
              {goal.closingBalance !== null ? <FinancialDataRow label="Closing balance" value={money(goal.closingBalance)} /> : null}
              <FinancialDataRow label="Allocation budget" value={money(goal.allocationBudget)} emphasized />
              <FinancialDataRow label="Auto-commit allocations" value={goal.autoCommitAllocations ? 'Enabled' : 'Disabled'} />
            </View>
            {isEditableGoal(goal) ? <ActionButton label="Allocate savings" icon="wallet" variant="secondary"
              onPress={() => { setAllocationSaved(undefined); setAllocation({}); }} /> : null}
          </Panel>
          {allocationSaved ? <FeedbackNotice title={allocationSaved} tone="success" /> : null}
          <SavingsMonthlyTargets key={`${goal.id}:${linkedTargetId ?? ''}`} goal={goal} client={client} refresh={refresh} linkedTargetId={linkedTargetId}
            onAllocate={(targetId) => { setAllocationSaved(undefined); setAllocation({ targetId }); }} />
        </View> : null}
      </LoadBoundary>
      {goal && allocation ? <SavingsAllocationSheet goal={goal} targetId={allocation.targetId} client={client} onCancel={() => setAllocation(undefined)}
        onSaved={(acknowledged) => {
          state.updateData(() => acknowledged);
          setAllocation(undefined);
          setAllocationSaved(acknowledged.savedAmount > goal.savedAmount ? 'Savings allocation committed' : 'Settings saved; no new amount was allocated');
        }} /> : null}
      <ConfirmationSheet visible={confirm} title="Close this savings goal?" confirmLabel="Close goal" busy={closing}
        subtitle="Closing records the final balance and makes this goal read-only. It doesn’t move money from your bank account."
        onCancel={() => { if (!flight.current) setConfirm(false); }} onConfirm={() => { void closeGoal(); }}>
        {failure ? <ErrorNotice error={failure} title="Couldn’t close the goal" detail="Refresh the goal before trying again if the closure wasn’t confirmed." /> : null}
      </ConfirmationSheet>
    </Screen>
  );
}

function Progress({ goal }: { goal: SavingsGoal }) {
  if (goal.targetAmount <= 0) return null;
  const progress = goal.savedAmount / goal.targetAmount * 100;
  return <ChartProgress percent={progress} label="Savings progress"
    valueText={progress.toLocaleString('en-ZA', { maximumFractionDigits: 1 }) + '%'} />;
}

const styles = StyleSheet.create({ stack: { gap: spacing.md }, row: { gap: spacing.xs } });
