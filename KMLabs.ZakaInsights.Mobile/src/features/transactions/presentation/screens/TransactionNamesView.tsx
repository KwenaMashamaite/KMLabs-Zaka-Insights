import { useCallback, useRef, useState } from 'react';
import { usePreventRemove } from '@react-navigation/native';
import { Pill } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../../shared/components/ConfirmationActions';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SearchField } from '../../../../shared/components/SearchField';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { TextField } from '../../../../shared/components/TextField';
import { EmptyState } from '../../../../shared/feedback/EmptyState';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionNameRule } from '../../models/TransactionNameRule';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { TransactionTabs } from '../components/TransactionTabs';

type NameDialog = { kind: 'edit' | 'delete'; rule: TransactionNameRule };

const keyFor = (rule: TransactionNameRule) => rule.provider + ':' + rule.id;

export function TransactionNamesView({ client }: { client: ITransactionsApiClient }) {
  const { colors } = useAppTheme();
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
  const rules = state.data ?? [];
  const search = query.trim().toLowerCase();
  const matches = rules.filter(({ name }) => name.toLowerCase().includes(search))
    .sort((a, b) => a.name.localeCompare(b.name));
  const validEdit = dialog?.kind === 'edit' && name.trim().length > 0 &&
    (name.trim() !== dialog.rule.name || future !== dialog.rule.applyToFutureTransactions);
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
    if (!dialog || flight.current || (dialog.kind === 'edit' && !validEdit)) return;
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
      refresh();
    } catch (failure) {
      setError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  return (
    <Screen backdrop="home" edges={['top', 'left', 'right']}
      header={<ScreenHeader title="Transaction names" description="Manage saved names and choose which ones to reuse on future imports." />}
      refreshControl={busy ? undefined : refreshControl}>
      <View style={styles.stack}>
        <TransactionTabs active="names" />
        <View style={styles.hint}>
          <ControlIcon name="info" color={colors.informationText} size={18} />
          <Text style={[typography.body, styles.fill, { color: colors.informationText }]}>
            When you rename a transaction, the name you choose appears here above the original description from your bank statement.
          </Text>
        </View>
        {rules.length > 0 ? <SearchField accessibilityLabel="Search saved names" placeholder="Search saved names"
          value={query} onChangeText={setQuery} onClear={() => setQuery('')} clearAccessibilityLabel="Clear saved-name search" /> : null}
        <LoadBoundary state={state} empty={false} loadingLabel="Loading saved names"
          failureTitle="Couldn’t load transaction names" emptyTitle="" emptyMessage="" onRetry={refresh}>
          {matches.length ? <View style={styles.stack}>
            {matches.map((rule) => (
              <Panel key={keyFor(rule)} style={styles.stack}>
                <View style={styles.titleRow}>
                  <Text style={[typography.contentHeading, styles.name, { color: colors.text }]}>{rule.name}</Text>
                  <Pill compact label={rule.applyToFutureTransactions ? 'Existing & future' : 'Existing only'}
                    tone={rule.applyToFutureTransactions ? 'positive' : 'neutral'} />
                </View>
                <NameSource rule={rule} />
                <View style={styles.actions}>
                  <ActionButton style={styles.action} label="Edit name" accessibilityLabel={`Edit name: ${rule.name}`}
                    icon="edit" variant="secondary" onPress={() => open('edit', rule)} />
                  <ActionButton style={styles.action} label="Delete name" accessibilityLabel={`Delete name: ${rule.name}`}
                    icon="trash" variant="danger" onPress={() => open('delete', rule)} />
                </View>
              </Panel>
            ))}
          </View> : <EmptyState icon="edit" title={rules.length ? 'No matching names' : 'No saved names yet'}
            message={rules.length ? 'Try another name or clear your search.' : 'Open a transaction and choose Name to give it a name you’ll recognise.'} />}
        </LoadBoundary>
      </View>
      {dialog?.kind === 'edit' ? (
        <BottomSheet visible title="Edit saved name" onClose={close} dismissible={!busy}
          footer={<SheetConfirmationAction confirmLabel="Save name" busy={busy} confirmDisabled={!validEdit} onConfirm={() => void save()} />}>
          <View style={styles.stack}>
            <Panel style={styles.source}>
              <Text style={[typography.compactLabel, { color: colors.informationText }]}>Original statement description</Text>
              <NameSource rule={dialog.rule} />
            </Panel>
            <TextField label="Transaction name" value={name} onChangeText={setName} disabled={busy} />
            <SelectablePanel multiple label="Apply to future imports" selected={future}
              description={`Use this name for new transactions with the same description from ${bankProviderPresentation(dialog.rule.provider).label}.`}
              onPress={() => { if (!flight.current) setFuture((enabled) => !enabled); }} />
            {error ? <FeedbackNotice title="Couldn’t save this name" message={error} /> : null}
          </View>
        </BottomSheet>
      ) : dialog?.kind === 'delete' ? (
        <ConfirmationSheet visible title="Delete saved name?" confirmLabel="Delete name" busy={busy} danger
          onCancel={close} onConfirm={() => void save()}>
          <View style={styles.stack}>
            <Panel style={styles.source}>
              <Text style={[typography.contentHeading, { color: colors.text }]}>{dialog.rule.name}</Text>
              <NameSource rule={dialog.rule} />
            </Panel>
            <Text style={[typography.body, { color: colors.muted }]}>
              Matching transactions will show the original bank description again. Your transactions won’t be deleted.
            </Text>
            {error ? <FeedbackNotice title="Couldn’t delete this name" message={error} /> : null}
          </View>
        </ConfirmationSheet>
      ) : null}
    </Screen>
  );
}

function NameSource({ rule }: { rule: TransactionNameRule }) {
  const { colors } = useAppTheme();
  return <View style={styles.source}>
    <View style={styles.provider}>
      <BankProviderIcon provider={rule.provider} size={23} />
      <Text style={[typography.body, styles.fill, { color: colors.text }]}>{bankProviderPresentation(rule.provider).label}</Text>
    </View>
    <Text style={[typography.body, { color: colors.muted }]}>{rule.description}</Text>
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  source: { gap: spacing.sm },
  hint: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
  provider: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  titleRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'flex-start', gap: spacing.sm },
  name: { flexBasis: 120, flexGrow: 1, flexShrink: 1, minWidth: 0 },
  fill: { flex: 1, minWidth: 0 },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  action: { flexGrow: 1, flexBasis: 128 },
});
