import { EmptyState } from '../../../shared/feedback/EmptyState';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { toAppError } from '../../../shared/errors/errors';
import type { AppError } from '../../../shared/errors/AppError';
import { usePreventRemove } from '@react-navigation/native';
import { useRef, useState } from 'react';
import { Text, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../shared/components/ConfirmationActions';
import { Panel } from '../../../shared/components/Panel';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { TextField } from '../../../shared/components/TextField';
import { Toggle } from '../../../shared/components/Toggle';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { SavingsGoal } from '../models/SavingsGoal';
import type { ISavingsApiClient } from '../services/ISavingsApiClient';
import { eligibleAllocationTargets, manualAllocation, projectedAllocations } from '../viewmodels/savingsAllocation';

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
type AllocationMode = 'automatic' | 'manual';

export function SavingsAllocationSheet({ goal, targetId, client, onCancel, onSaved }: {
  goal: SavingsGoal; targetId?: number; client: ISavingsApiClient; onCancel: () => void; onSaved: (result: SavingsGoal) => void;
}) {
  const { colors } = useAppTheme();
  const [mode, setMode] = useState<AllocationMode>(targetId === undefined ? 'automatic' : 'manual');
  const [autoCommit, setAutoCommit] = useState(goal.autoCommitAllocations);
  const [draft, setDraft] = useState<Record<number, string>>({});
  const [durable, setDurable] = useState(false);
  const [error, setError] = useState<AppError>();
  const flight = useRef(false);
  usePreventRemove(durable, () => {});
  const targets = eligibleAllocationTargets(goal).filter((row) => targetId === undefined || row.id === targetId);
  const manual = manualAllocation(goal, draft, targetId);
  const forecast = mode === 'automatic' ? projectedAllocations(goal) : [];
  const allocated = mode === 'automatic' ? forecast.reduce((total, item) => total + item.amount, 0) : manual.total ?? 0;
  const canSubmit = goal.status.toLowerCase() === 'in progress' && goal.allocationBudget > 0
    && targets.length > 0 && allocated > 0 && (mode === 'automatic' || !manual.error);

  async function commit() {
    if (flight.current || !canSubmit) return;
    flight.current = true;
    setDurable(true);
    setError(undefined);
    try {
      const confirmed = await client.commitAllocation(goal, {
        useAutomaticAllocation: mode === 'automatic',
        autoCommitAllocations: autoCommit,
        allocations: mode === 'automatic' ? [] : manual.allocations ?? [],
      }, new AbortController().signal);
      onSaved(confirmed);
    } catch (cause) {
      setError(toAppError(cause));
    } finally {
      flight.current = false;
      setDurable(false);
    }
  }

  return <BottomSheet visible title={targetId === undefined ? 'Allocate savings' : 'Allocate to target'} subtitle={goal.name}
    dismissible={!durable} onClose={() => { if (!flight.current) onCancel(); }}
    footer={<SheetConfirmationAction confirmLabel="Commit allocation" confirmDisabled={!canSubmit} busy={durable}
      onConfirm={() => { void commit(); }} />}>
    <Panel style={{ gap: spacing.xs }}>
      <Text style={[typography.caption, { color: colors.muted }]}>Available to allocate</Text>
      <Text style={[typography.display, { color: colors.text }]}>{money.format(goal.allocationBudget)}</Text>
    </Panel>
    {targetId === undefined ? <SegmentedTabs<AllocationMode> value={mode} compact label="Allocation method" onChange={(next) => { if (!durable) setMode(next); }}
      options={[{ value: 'automatic', label: 'Automatic' }, { value: 'manual', label: 'Manual' }]} /> : null}
    <View style={{ flexDirection: 'row', alignItems: 'center', gap: spacing.sm }}>
      <Text style={[typography.body, { color: colors.text, flex: 1 }]}>Auto-commit future allocations</Text>
      <Toggle accessibilityLabel="Auto-commit future allocations" value={autoCommit} disabled={durable} onValueChange={setAutoCommit} />
    </View>
    {targets.length === 0 ? <EmptyState icon="wallet" compact title="No eligible targets" message="There are no remaining target amounts to allocate to." /> : null}
    {goal.allocationBudget <= 0 ? <EmptyState icon="wallet" compact title="No new savings to allocate" /> : null}
    {mode === 'automatic' && forecast.length ? <Text style={[typography.caption, { color: colors.muted }]}>
      Suggested allocation. The server confirms the final amounts when you commit.
    </Text> : null}
    {targets.map((target) => mode === 'automatic' ? <Panel key={target.id} style={{ gap: spacing.xs }}>
      <Text style={[typography.contentHeading, { color: colors.text }]}>{target.name}</Text>
      <Text style={[typography.body, { color: colors.muted }]}>{money.format(forecast.find((row) => row.targetId === target.id)?.amount ?? 0)} suggested</Text>
    </Panel> : <TextField key={target.id} label={target.name + ' · ' + money.format(target.targetAmount - target.savedAmount) + ' remaining'}
      keyboardType="decimal-pad" disabled={durable} value={draft[target.id] ?? ''} onChangeText={(value) => { setError(undefined); setDraft((old) => ({ ...old, [target.id]: value })); }} />)}
    {mode === 'manual' && manual.error ? <FeedbackNotice title={manual.error} /> : null}
    <Text style={[typography.body, { color: colors.text }]}>Allocated · {money.format(allocated)} · Remaining {money.format(Math.max(0, goal.allocationBudget - allocated))}</Text>
    {error ? <ErrorNotice error={error} title="Couldn’t confirm this allocation" detail="Refresh before retrying to check whether the allocation was applied." /> : null}
  </BottomSheet>;
}
