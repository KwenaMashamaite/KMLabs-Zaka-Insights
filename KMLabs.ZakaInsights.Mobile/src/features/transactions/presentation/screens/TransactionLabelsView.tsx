import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useCallback, useRef, useState } from 'react';
import { usePreventRemove } from '@react-navigation/native';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SearchField } from '../../../../shared/components/SearchField';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../../theme/layoutTokens';
import { CustomTransactionCategory } from '../../models/CustomTransactionCategory';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { suppliedTransactionLabels, transactionLabelFailure, validateTransactionLabel } from '../../viewmodels/transactionLabelRules';
import { GroupingCategoryRow } from '../components/GroupingCategoryRow';

type LabelDialog = { kind: 'create' } | { kind: 'actions' | 'rename' | 'delete'; label: CustomTransactionCategory };

export function TransactionLabelsView({ client, onBack }: { client: ITransactionsApiClient; onBack: () => void }) {
  const [tab, setTab] = useState<'custom' | 'supplied'>('custom');
  const [search, setSearch] = useState('');
  const [dialog, setDialog] = useState<LabelDialog | null>(null);
  const [draft, setDraft] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const flight = useRef(false);
  const load = useCallback(async (signal: AbortSignal) => {
    const [custom, options] = await Promise.all([client.getCustomCategories(signal), client.getCategoryOptions(signal)]);
    return { custom, options };
  }, [client]);
  const state = useLoadBoundary('transaction-labels', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const custom = state.data?.custom ?? [];
  const supplied = suppliedTransactionLabels(state.data?.options ?? [], custom);
  const editing = dialog?.kind === 'rename' ? dialog.label : undefined;
  const validation = validateTransactionLabel(draft, custom, supplied.map(({ name }) => name), editing?.id);
  const query = search.trim().toLowerCase();
  const ownMatches = custom.filter(({ name }) => name.toLowerCase().includes(query)).sort((a, b) => a.name.localeCompare(b.name));
  const suppliedMatches = supplied.filter(({ name, providers }) => `${name} ${[...providers].join(' ')}`.toLowerCase().includes(query));
  usePreventRemove(busy, () => {});

  function close() {
    if (flight.current) return;
    setDialog(null);
    setError(null);
  }

  async function mutate() {
    if (flight.current || !dialog || !state.data || dialog.kind === 'actions') return;
    const removing = dialog.kind === 'delete';
    if (!removing && validation) return;

    flight.current = true;
    setBusy(true);
    setError(null);
    const signal = new AbortController().signal;
    try {
      if (dialog.kind === 'delete') {
        await client.deleteCustomCategory(dialog.label.id, signal);
        state.updateData((data) => ({ ...data, custom: data.custom.filter(({ id }) => id !== dialog.label.id) }));
      } else {
        const saved = dialog.kind === 'rename' ? await client.renameCustomCategory(dialog.label.id, draft.trim(), signal)
          : await client.createCustomCategory(draft.trim(), signal);
        state.updateData((data) => ({ ...data, custom: [...data.custom.filter(({ id }) => id !== saved.id), saved] }));
      }
      setDialog(null);
      setDraft('');
      refresh();
    } catch (failure) {
      setError(transactionLabelFailure(failure, removing ? 'delete' : 'save'));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  const chosen = dialog && dialog.kind !== 'create' ? dialog.label : null;
  return (
    <Screen header={<ScreenHeader title="Transaction labels" eyebrow="Transactions" description="Browse provider labels or manage your own without changing grouping categories."
      onBack={busy ? undefined : onBack} titleAction={tab === 'custom' ? <ActionButton label="New label" icon="plus" disabled={!state.data || busy}
        onPress={() => { setDraft(''); setError(null); setDialog({ kind: 'create' }); }} /> : undefined} />}
      refreshControl={busy ? undefined : refreshControl}>
      <View style={styles.stack}>
        <SegmentedTabs label="Transaction label source" value={tab} onChange={setTab} options={[
          { value: 'custom', label: 'Custom' }, { value: 'supplied', label: 'Supplied' },
        ]} />
        <SearchField placeholder="Search labels" value={search} onChangeText={setSearch} />
        <LoadBoundary state={state} empty={tab === 'custom' ? ownMatches.length === 0 : suppliedMatches.length === 0}
          loadingLabel="Loading transaction labels" failureTitle="Couldn’t load transaction labels"
          emptyTitle={query ? 'No matching labels' : tab === 'custom' ? 'No custom labels' : 'No supplied labels available'}
          emptyMessage={query ? 'Try another search.' : tab === 'custom' ? 'Add a label to categorise individual transactions.' : 'No provider labels were returned.'}
          onRetry={refresh}>
          {tab === 'custom' ? ownMatches.map((label) => <SheetAction key={label.id} icon="category" label={label.name}
            hint="Custom transaction label" onPress={() => setDialog({ kind: 'actions', label })} />)
            : suppliedMatches.map((label) => <GroupingCategoryRow key={label.name} label={label.name}
              description={`${[...label.providers].sort().join(', ')} · Read-only`} />)}
        </LoadBoundary>
      </View>
      <BottomSheet visible={dialog?.kind === 'actions'} title={chosen?.name ?? 'Custom label'} onClose={close}
        footer={<ActionButton label="Close" variant="secondary" onPress={close} />}>
        {chosen ? <>
          <SheetAction icon="edit" label="Rename label" onPress={() => { setDraft(chosen.name); setDialog({ kind: 'rename', label: chosen }); }} />
          <SheetAction icon="close" label="Delete custom label" onPress={() => setDialog({ kind: 'delete', label: chosen })} />
        </> : null}
      </BottomSheet>
      <BottomSheet visible={dialog?.kind === 'create' || dialog?.kind === 'rename'}
        title={editing ? 'Rename label' : 'New transaction label'} onClose={close} dismissible={!busy}
        footer={<SheetActionFooter>
          <ActionButton label="Cancel" variant="secondary" onPress={close} disabled={busy} />
          <ActionButton label="Save label" onPress={() => { void mutate(); }} busy={busy} disabled={!!validation} />
        </SheetActionFooter>}>
        <View style={styles.stack}>
          <TextField label="Label name" placeholder="Enter a name" value={draft}
            onChangeText={(value) => { setDraft(value); setError(null); }} disabled={busy}
            error={draft.trim() ? validation : undefined} />
          {error ? <FeedbackNotice title={error} compact /> : null}
        </View>
      </BottomSheet>
      <ConfirmationSheet visible={dialog?.kind === 'delete'} title="Delete custom label?" subtitle={chosen?.name}
        danger busy={busy} onCancel={close} confirmLabel="Delete label" onConfirm={() => { void mutate(); }}>
        <FeedbackNotice title="Only the label is removed" message="Transactions won’t be deleted. Labels in use can’t be removed." tone="warning" />
        {error ? <FeedbackNotice title={error} compact /> : null}
      </ConfirmationSheet>
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md }, row: { flexDirection: 'row', gap: spacing.sm }, fill: { flex: 1 },
});
