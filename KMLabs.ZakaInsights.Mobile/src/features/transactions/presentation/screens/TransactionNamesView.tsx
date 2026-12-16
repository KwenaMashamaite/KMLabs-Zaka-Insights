import { useCallback, useRef, useState } from 'react';
import { usePreventRemove } from '@react-navigation/native';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SearchField } from '../../../../shared/components/SearchField';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionNameRule } from '../../models/TransactionNameRule';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionChanges } from '../TransactionChanges';

interface TransactionNamesViewProps {
  client: ITransactionsApiClient;
  onBack: () => void;
  originRouteKey: string;
}

type NameDialog = { kind: 'edit' | 'delete'; rule: TransactionNameRule };

const keyFor = (rule: TransactionNameRule) => rule.provider + ':' + rule.id;

export function TransactionNamesView({ client, onBack, originRouteKey }: TransactionNamesViewProps) {
  const { colors } = useAppTheme();
  const { refreshOrigin } = useTransactionChanges();
  const load = useCallback((signal: AbortSignal) => client.getNameRules(signal), [client]);
  const state = useLoadBoundary('transaction-names', load);
  const [query, setQuery] = useState('');
  const [dialog, setDialog] = useState<NameDialog>();
  const [name, setName] = useState('');
  const [future, setFuture] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string>();
  const flight = useRef(false);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const matches = (state.data ?? []).filter(({ name }) => name.toLowerCase().includes(query.trim().toLowerCase()))
    .sort((a, b) => a.name.localeCompare(b.name));
  usePreventRemove(busy, () => {});

  function open(kind: NameDialog['kind'], rule: TransactionNameRule) {
    setName(rule.name);
    setFuture(rule.applyToFutureTransactions);
    setError(undefined);
    setDialog({ kind, rule });
  }

  function close() {
    if (flight.current) return;
    setDialog(undefined);
    setError(undefined);
  }

  async function save() {
    if (!dialog || flight.current || (dialog.kind === 'edit' && !name.trim())) return;
    const { kind, rule } = dialog;
    const signal = new AbortController().signal;
    flight.current = true;
    setBusy(true);
    setError(undefined);
    try {
      if (kind === 'delete') {
        await client.deleteNameRule(rule.provider, rule.id, signal);
        state.updateData((items) => items.filter((item) => keyFor(item) !== keyFor(rule)));
      } else {
        const draft = { name: name.trim(), applyToFutureTransactions: future };
        await client.updateNameRule(rule.provider, rule.id, draft, signal);
        state.updateData((items) => items.map((item) => keyFor(item) === keyFor(rule) ? { ...item, ...draft } : item));
      }
      setDialog(undefined);
      refreshOrigin(originRouteKey);
      refresh();
    } catch (failure) {
      setError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  return (
    <Screen header={<ScreenHeader title="Transaction names" eyebrow="Transactions" description="Review or change the display names saved for matching transactions."
      onBack={busy ? undefined : onBack} />} refreshControl={busy ? undefined : refreshControl}>
      <View style={styles.stack}>
        <SearchField placeholder="Search saved names" value={query} onChangeText={setQuery} />
        <LoadBoundary state={state} empty={!matches.length} loadingLabel="Loading saved names"
          failureTitle="Couldn’t load transaction names" emptyTitle={query.trim() ? 'No matching names' : 'No saved transaction names'}
          emptyMessage={query.trim() ? 'Try another name.' : 'Name a transaction from its actions menu.'}
          onRetry={refresh} refreshingLabel="Refreshing names…">
          <View style={styles.stack}>
            {matches.map((rule) => (
              <Panel key={keyFor(rule)} style={styles.stack}>
                <Text style={[typography.contentHeading, { color: colors.text }]}>{rule.name}</Text>
                <Text style={[typography.body, { color: colors.text }]}>{rule.description}</Text>
                <Text style={[typography.caption, { color: colors.muted }]}>{rule.provider} · {rule.applyToFutureTransactions ? 'Applies to future imports' : 'Existing assignments only'}</Text>
                <View style={styles.actions}>
                  <ActionButton label="Edit name" icon="edit" variant="secondary" onPress={() => open('edit', rule)} />
                  <ActionButton label="Delete name" variant="secondary" onPress={() => open('delete', rule)} />
                </View>
              </Panel>
            ))}
          </View>
        </LoadBoundary>
      </View>
      {dialog?.kind === 'edit' ? (
        <BottomSheet visible title="Edit saved name" subtitle={dialog.rule.description} onClose={close} dismissible={!busy}
          footer={<ConfirmationActions confirmLabel="Save name" busy={busy} confirmDisabled={!name.trim()} onCancel={close} onConfirm={() => void save()} />}>
          <TextField label="Transaction name" value={name} onChangeText={setName} disabled={busy} />
          <SelectablePanel multiple label="Apply to future transactions" selected={future}
            description="Continue naming future imports with this description." onPress={() => { if (!flight.current) setFuture(!future); }} />
          {error ? <FeedbackNotice title="Couldn’t save this name" message={error} /> : null}
        </BottomSheet>
      ) : dialog?.kind === 'delete' ? (
        <ConfirmationSheet visible title="Delete this transaction name?"
          subtitle={dialog.rule.name + ' · ' + dialog.rule.provider + '. The assigned name will be removed from matching transactions.'}
          confirmLabel="Delete name" busy={busy} danger onCancel={close} onConfirm={() => void save()}>
          {error ? <FeedbackNotice title="Couldn’t delete this name" message={error} /> : null}
        </ConfirmationSheet>
      ) : null}
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md }, actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm } });
