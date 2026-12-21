import { SuccessFeedback } from '../../../shared/feedback/SuccessFeedback';
import { StateText } from '../../../shared/feedback/StateText';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import { errorMessageOf } from '../../../shared/errors/errors';
import { usePreventRemove } from '@react-navigation/native';
import { useRef, useState } from 'react';
import { Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../shared/components/ConfirmationActions';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { SelectField } from '../../../shared/components/SelectField';
import { SheetAction } from '../../../shared/components/SheetAction';
import { TextField } from '../../../shared/components/TextField';
import { Toggle } from '../../../shared/components/Toggle';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { SavingsGoal } from '../models/SavingsGoal';
import type { SavingsTarget } from '../models/SavingsTarget';
import type { ISavingsApiClient } from '../services/ISavingsApiClient';
import { goalTargetMonths, targetDraftResult } from '../viewmodels/monthlyTargets';
import type { TargetDraft } from '../viewmodels/monthlyTargets';

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
const months = new Intl.DateTimeFormat('en-ZA', { month: 'long', year: 'numeric', timeZone: 'UTC' });
const monthLabel = (month: string) => months.format(new Date(month + '-01T12:00:00Z'));

export function SavingsMonthlyTargets({ goal, client, refresh, onAllocate, linkedTargetId }: {
  goal: SavingsGoal; client: ISavingsApiClient; refresh: () => void; onAllocate?: (id: number) => void; linkedTargetId?: number;
}) {
  const { colors } = useAppTheme();
  const [selected, setSelected] = useState<SavingsTarget | undefined>(() => linkedTargetId === undefined ? undefined : goal.targets.find(item => item.id === linkedTargetId));
  const [draft, setDraft] = useState<TargetDraft>();
  const [editing, setEditing] = useState<number>();
  const [picker, setPicker] = useState(false);
  const [remove, setRemove] = useState<SavingsTarget>();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string>();
  const [result, setResult] = useState<string>();
  const [hidden, setHidden] = useState<ReadonlySet<number>>(new Set());
  const flight = useRef(false);
  usePreventRemove(busy, () => {});
  const editable = goal.status.toLowerCase() === 'in progress';
  const supported = goalTargetMonths(goal.startDate, goal.targetDate);
  const available = supported.filter((key) => key >= new Date().toISOString().slice(0, 7));
  const validation = draft ? targetDraftResult(goal, draft, editing) : undefined;
  const visibleTargets = [...goal.targets].filter((item) => !hidden.has(item.id)).sort((a, b) => a.targetDate.localeCompare(b.targetDate));

  function begin(target?: SavingsTarget) {
    setEditing(target?.id);
    setDraft({ name: target?.name ?? '', amount: target?.targetAmount.toString() ?? '', month: target?.targetDate.slice(0, 7) ?? available[0] ?? '', repeat: false });
    setSelected(undefined);
    setError(undefined);
    setResult(undefined);
  }

  async function save() {
    if (!validation || 'error' in validation || flight.current) return;
    flight.current = true;
    setBusy(true);
    setError(undefined);
    try {
      await client.saveTarget(goal, validation, editing, new AbortController().signal);
      setResult(editing !== undefined ? 'Monthly target updated' : 'Monthly target saved');
      setDraft(undefined);
      refresh();
    } catch (failure) {
      setError(errorMessageOf(failure, 'Couldn’t save the target. Check that the month is still available and try again.'));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  async function confirmRemove() {
    if (!remove || !editable || flight.current) return;
    flight.current = true;
    setBusy(true);
    setError(undefined);
    try {
      await client.removeTarget(goal, remove.id, new AbortController().signal);
      setHidden((current) => new Set([...current, remove.id]));
      setResult('Monthly target removed');
      setRemove(undefined);
      refresh();
    } catch (failure) {
      setError(errorMessageOf(failure, 'Couldn’t remove this target. Refresh before trying again.'));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  return <View style={{ gap: spacing.sm }}>
    <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Monthly targets</Text>
    {result ? <SuccessFeedback title={result} onShown={() => setResult(undefined)} /> : null}
    {editable && available.length ? <ActionButton label="Add monthly target" variant="secondary" onPress={() => begin()} /> : null}
    {visibleTargets.length ? visibleTargets.map((target) => <SheetAction key={target.id} icon="budgets" label={target.name}
      hint={monthLabel(target.targetDate.slice(0, 7)) + ' · ' + money.format(target.savedAmount) + ' of ' + money.format(target.targetAmount)}
      onPress={() => setSelected(target)} />) : <EmptyState icon="wallet" compact title="No monthly targets" />}
    {selected ? <BottomSheet visible title={selected.name} subtitle={monthLabel(selected.targetDate.slice(0, 7))} onClose={() => setSelected(undefined)}>
      <Text style={[typography.body, { color: colors.text }]}>{money.format(selected.savedAmount)} saved of {money.format(selected.targetAmount)}</Text>
      {editable ? <>
        {onAllocate && goal.allocationBudget > 0 && selected.savedAmount < selected.targetAmount ? <SheetAction icon="wallet" label="Allocate to target"
          onPress={() => { onAllocate(selected.id); setSelected(undefined); }} /> : null}
        {available.length ? <SheetAction icon="edit" label="Edit target" onPress={() => begin(selected)} /> : null}
        <ActionButton label="Remove target" variant="danger" onPress={() => { setRemove(selected); setSelected(undefined); setError(undefined); }} />
      </> : <StateText>This target is read-only.</StateText>}
    </BottomSheet> : null}
    {draft && !picker ? <BottomSheet visible title={editing === undefined ? 'Add monthly target' : 'Edit monthly target'} dismissible={!busy}
      onClose={() => { if (!flight.current) setDraft(undefined); }}
      footer={<SheetConfirmationAction confirmLabel="Save target" busy={busy} confirmDisabled={!validation || 'error' in validation}
        onConfirm={() => { void save(); }} />}>
      <TextField label="Target name" value={draft.name} disabled={busy} onChangeText={(name) => setDraft({ ...draft, name })} />
      <TextField label="Target amount (ZAR)" value={draft.amount} disabled={busy} keyboardType="decimal-pad" onChangeText={(amount) => setDraft({ ...draft, amount })} />
      <SelectField label="Target month" value={draft.month ? monthLabel(draft.month) : 'Choose month'} disabled={busy} onPress={() => setPicker(true)} />
      {editing === undefined ? <View style={{ flexDirection: 'row', alignItems: 'center', gap: spacing.sm }}>
        <Text style={[typography.body, { color: colors.text, flex: 1 }]}>Repeat across the goal period</Text>
        <Toggle accessibilityLabel="Repeat across the goal period" value={draft.repeat} disabled={busy} onValueChange={(repeat) => setDraft({ ...draft, repeat })} />
      </View> : null}
      {draft.repeat ? <FeedbackNotice title="Creates one target in each goal month" message="Every month must still be eligible and free of another target." tone="info" /> : null}
      {validation && 'error' in validation && draft.name && draft.amount ? <FeedbackNotice title={validation.error ?? 'Check target values'} /> : null}
      {error ? <FeedbackNotice title={error} /> : null}
    </BottomSheet> : null}
    {draft && picker ? <BottomSheet visible title="Target month" onClose={() => setPicker(false)}>
      {available.map((month) => <SelectablePanel key={month} label={monthLabel(month)} selected={month === draft.month}
        onPress={() => { setDraft({ ...draft, month }); setPicker(false); }} />)}
    </BottomSheet> : null}
    {remove ? <ConfirmationSheet visible title="Remove this target?" subtitle={remove.name + ' · ' + monthLabel(remove.targetDate.slice(0, 7))}
      confirmLabel="Remove target" danger busy={busy} onCancel={() => setRemove(undefined)} onConfirm={() => { void confirmRemove(); }}>
      <FeedbackNotice title="The target will be removed from this goal" message="This won’t withdraw money from your bank account." tone="warning" />
      {error ? <FeedbackNotice title={error} /> : null}
    </ConfirmationSheet> : null}
  </View>;
}
