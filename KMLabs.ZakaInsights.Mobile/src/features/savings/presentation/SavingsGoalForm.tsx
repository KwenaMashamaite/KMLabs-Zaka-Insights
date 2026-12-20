import { EmptyState } from '../../../shared/feedback/EmptyState';
import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useEffect, useRef, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SavingsAccountTrigger, SavingsAccountOption } from './SavingsAccountControls';
import { SelectField } from '../../../shared/components/SelectField';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { TextField } from '../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import type { SavingsGoal } from '../models/SavingsGoal';
import type { ISavingsApiClient } from '../services/ISavingsApiClient';
import { savingsAccountKey, savingsAccountLabel } from '../viewmodels/savingsBalances';
import { eligibleGoalAccounts, savingsGoalDraft } from '../viewmodels/savingsGoalDraft';

interface SavingsGoalFormProps {
  client: ISavingsApiClient;
  goal?: SavingsGoal;
  accountKey: string | null;
  onBack: () => void;
  onSaved: (goal: SavingsGoal, accountKey: string) => void;
}

const month = new Intl.DateTimeFormat('en-ZA', { month: 'long', year: 'numeric', timeZone: 'UTC' });
const monthLabel = (value: string) => value ? month.format(new Date(value + '-01T12:00:00Z')) : 'Choose a month';

export function SavingsGoalForm({ client, goal, accountKey, onBack, onSaved }: SavingsGoalFormProps) {
  const [selectedKey, setSelectedKey] = useState(accountKey);
  const [picker, setPicker] = useState<'account' | 'start' | 'due'>();
  const today = new Date().toISOString().slice(0, 10);
  const months = Array.from({ length: 12 }, (_, index) => today.slice(0, 4) + '-' + String(index + 1).padStart(2, '0'));
  const starts = months.filter((value) => value + '-01' >= today);
  const [draft, setDraft] = useState({
    name: goal?.name ?? '', amount: goal ? String(goal.targetAmount) : '',
    start: goal?.startDate.slice(0, 7) ?? starts[0] ?? '', due: goal?.targetDate.slice(0, 7) ?? starts[0] ?? '',
  });
  const [busy, setBusy] = useState(false);
  const [saved, setSaved] = useState<{ goal: SavingsGoal; key: string }>();
  const [error, setError] = useState<string>();
  const flight = useRef(false);
  const load = useCallback(async (signal: AbortSignal) => {
    const [accounts, goals] = await Promise.all([client.getAccounts(signal), client.getGoals(signal)]);
    return { accounts: eligibleGoalAccounts(accounts), goals };
  }, [client]);
  const state = useLoadBoundary('savings-goal-form', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const accounts = state.data?.accounts ?? [];
  const account = goal ? accounts.find((item) => item.accountNumber === goal.accountNumber)
    : accounts.find((item) => savingsAccountKey(item) === selectedKey);
  const freshGoal = goal ? state.data?.goals.find((item) => item.id === goal.id && item.accountNumber === goal.accountNumber) : undefined;
  const validation = savingsGoalDraft(draft, account, state.data?.goals ?? [], freshGoal, today);
  const canSave = !!state.data && state.activity === 'idle' && !state.failure && 'request' in validation && (!goal || freshGoal) && !saved;
  usePreventRemove(busy, () => {});
  useEffect(() => { if (saved) onSaved(saved.goal, saved.key); }, [onSaved, saved]);

  async function save() {
    if (!canSave || !('request' in validation) || !account || flight.current) return;
    flight.current = true;
    setBusy(true);
    setError(undefined);
    try {
      const result = await client.saveGoal(account.accountNumber, goal?.id, validation.request, new AbortController().signal);
      setSaved({ goal: result, key: savingsAccountKey(account) });
    } catch (failure) {
      setError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  return (
    <Screen header={<ScreenHeader title={goal ? 'Edit savings goal' : 'New savings goal'} eyebrow="Savings"
      description={goal ? 'Update the amount and timing for this goal.' : 'Set a target amount and choose where to save.'} onBack={busy ? undefined : onBack} />}
      refreshControl={busy ? undefined : refreshControl}
      footer={<ConfirmationActions confirmLabel="Save goal" confirmDisabled={!canSave} busy={busy} onCancel={onBack} onConfirm={() => void save()} />}>
      <View style={styles.stack}>
        <LoadBoundary state={state} empty={!accounts.length || (!!goal && !freshGoal)}
          loadingLabel="Loading eligible savings accounts" failureTitle="Couldn’t load savings accounts and goals"
          emptyTitle={goal ? 'This goal is no longer available' : 'No eligible savings accounts'}
          emptyMessage="Check the eligible accounts and imported savings statements." onRetry={refresh}>
          <View style={styles.stack}>
            <SavingsAccountTrigger label="Savings account" account={account} value={account ? savingsAccountLabel(account) + ' · •••• ' + account.accountNumber.slice(-4) : 'Choose an eligible account'}
              disabled={!!goal || busy} onPress={() => setPicker('account')} />
            <TextField label="Goal name" value={draft.name} disabled={busy} onChangeText={(name) => setDraft({ ...draft, name })} />
            <TextField label="Goal amount (R)" value={draft.amount} disabled={busy} keyboardType="decimal-pad" onChangeText={(amount) => setDraft({ ...draft, amount })} />
            <SelectField label="Start month" value={monthLabel(draft.start)} disabled={busy} onPress={() => setPicker('start')} />
            <SelectField label="Due month" value={monthLabel(draft.due)} disabled={busy} onPress={() => setPicker('due')} />
            {!starts.length ? <EmptyState icon="calendar" compact title="No valid start months remain this year"
              message="The savings service accepts only a start month in the current year that has not already begun." /> : null}
            {'error' in validation && draft.name.trim() && draft.amount ? <FeedbackNotice title={validation.error} compact /> : null}
            {error ? <FeedbackNotice title="Couldn’t save the goal" message={error} /> : null}
          </View>
        </LoadBoundary>
      </View>
      {picker ? <BottomSheet visible title={picker === 'account' ? 'Choose savings account' : picker === 'start' ? 'Choose start month' : 'Choose due month'}
        onClose={() => setPicker(undefined)}>
        {picker === 'account' ? accounts.map((item) => <SavingsAccountOption key={savingsAccountKey(item)} account={item} title={savingsAccountLabel(item)} selected={selectedKey === savingsAccountKey(item)}
          detail={item.provider + ' · •••• ' + item.accountNumber.slice(-4)} onPress={() => { setSelectedKey(savingsAccountKey(item)); setPicker(undefined); }} />)
          : (picker === 'start' ? starts : months.filter((value) => value >= (draft.start || today.slice(0, 7)))).map((value) =>
            <SelectablePanel key={value} label={monthLabel(value)} selected={draft[picker] === value}
              onPress={() => { setDraft({ ...draft, [picker]: value }); setPicker(undefined); }} />)}
        {picker === 'start' && !starts.length ? <EmptyState icon="calendar" compact title="No available start month this year" /> : null}
      </BottomSheet> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
