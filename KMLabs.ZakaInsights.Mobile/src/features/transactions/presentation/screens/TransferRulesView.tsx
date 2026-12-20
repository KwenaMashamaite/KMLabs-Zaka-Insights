import { useWorkspacePosition } from '../../../../application/navigation/useWorkspacePosition';
import { usePreventRemove } from '@react-navigation/native';
import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { useCallback, useEffect, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { classifyLoadFailure } from '../../../../shared/feedback/LoadController';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { transferRuleAccount, transferRuleScope, transferRuleType } from '../../viewmodels/transferRuleFormatting';

type ViewProps = NativeStackScreenProps<TransactionStackParamList, 'TransferRules'>;

export function TransferRulesView({ client, navigation, deletedRuleId, deletedRuleName, savedRule }: {
  client: ITransactionsApiClient; navigation: ViewProps['navigation']; deletedRuleId?: number; deletedRuleName?: string; savedRule?: boolean;
}) {
  const [tab, setTab] = useWorkspacePosition<'system' | 'personal'>('rulesPanel', 'system');
  const load = useCallback(async (signal: AbortSignal) => {
    const [system, personal] = await Promise.all([client.getSystemTransferRules(signal), client.getPersonalTransferRules(signal)]);
    return { system, personal };
  }, [client]);
  const state = useLoadBoundary('transfer-rules', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  useEffect(() => {
    if (deletedRuleId == null) return;
    setTab('personal');
    state.updateData((data) => ({ ...data, personal: data.personal.filter(({ id }) => id !== deletedRuleId) }));
    void state.refresh();
  }, [deletedRuleId, state.updateData, state.refresh]);
  useEffect(() => { if (savedRule) setTab('personal'); }, [savedRule]);
  const personal = state.data?.personal.filter(({ id }) => id !== deletedRuleId) ?? [];

  return (
    <Screen edges={['top', 'left', 'right']} header={<ScreenHeader title="Transfers" description="Browse the rules that match transfers between accounts." onBack={navigation.goBack} />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        <PanelTabs label="Transfer rules" value={tab} onChange={setTab}
          options={[
            { value: 'system', label: 'System', panel: {
              tone: 'info', title: 'System rules are read-only', message: 'Availability follows your transfer settings.',
            } },
            { value: 'personal', label: 'Your rules' },
          ]} />
        {tab === 'personal' ? <ActionButton label="Add transfer rule" onPress={() => navigation.navigate('TransferRuleForm')} /> : null}
        {tab === 'personal' && savedRule ? <FeedbackNotice title="Transfer rule saved" tone="success" /> : null}
        {tab === 'personal' && deletedRuleName ? <FeedbackNotice title="Transfer rule deleted" tone="success"
          message={deletedRuleName + ' · Imported transactions were not deleted.'} /> : null}
        <LoadBoundary state={state} empty={tab === 'personal' ? !personal.length : !state.data?.system.length} loadingLabel="Loading transfer rules" failureTitle="Couldn’t load transfer rules"
          emptyTitle={tab === 'system' ? 'No system rules returned' : 'No personal transfer rules'} emptyMessage={tab === 'system'
            ? 'The server has not supplied system rules for this account.' : 'Your saved transfer rules will appear here.'} onRetry={refresh}>
          {tab === 'system' ? state.data?.system.map((rule) => (
            <SheetAction key={rule.key} icon="lock" label={rule.name} hint={`${rule.provider} · ${rule.isEnabled ? 'Enabled' : 'Disabled'}`}
              onPress={() => navigation.navigate('TransferRuleDetail', { kind: 'system', rule })} />
          )) : personal.map((rule) => (
            <SheetAction key={rule.id} icon="split" label={rule.name} hint={`${transferRuleType(rule.type)} · ${transferRuleScope(rule)}`}
              onPress={() => navigation.navigate('TransferRuleDetail', { kind: 'personal', rule })} />
          ))}
        </LoadBoundary>
      </View>
    </Screen>
  );
}

export function TransferRuleDetailView({ route, navigation, client }: NativeStackScreenProps<TransactionStackParamList, 'TransferRuleDetail'>
  & { client: ITransactionsApiClient }) {
  const { colors } = useAppTheme();
  const detail = route.params;
  const rule = detail.rule;
  const [confirming, setConfirming] = useState(false);
  const [busy, setBusy] = useState(false);
  const [deleted, setDeleted] = useState<number>();
  const [error, setError] = useState<string>();
  const flight = useRef(false);
  usePreventRemove(busy, () => {});
  useEffect(() => {
    if (deleted !== undefined && !busy) navigation.popTo('TransferRules', { deletedRuleId: deleted, deletedRuleName: rule.name });
  }, [busy, deleted, navigation, rule.name]);

  async function remove() {
    if (detail.kind !== 'personal' || flight.current || deleted !== undefined || !confirming) return;
    flight.current = true;
    setBusy(true);
    setError(undefined);
    try {
      await client.deletePersonalTransferRule(detail.rule.id, new AbortController().signal);
      setConfirming(false);
      setDeleted(detail.rule.id);
    } catch (failure) {
      setError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  return (
    <Screen header={<ScreenHeader title={rule.name} description="Review how this rule identifies matching transfers." eyebrow="Transfer rule" subtitle={transferRuleType(rule.type)} onBack={busy ? undefined : navigation.goBack} />}>
      <View style={styles.stack}>
        {detail.kind === 'system' ? <>
          <FeedbackNotice title={detail.rule.isEnabled ? 'Enabled in settings' : 'Disabled in settings'}
            message={`${detail.rule.provider} · System rule, read-only`} tone="info" compact />
          <Facts title="Source pattern" lines={[detail.rule.sourcePattern]} />
          <Facts title="Destination pattern" lines={[detail.rule.destinationPattern]} />
          <Facts title="Match requirements" lines={[detail.rule.matchRequirements]} />
        </> : <>
          <Text style={[typography.body, { color: colors.muted }]}>{transferRuleScope(detail.rule)}</Text>
          <Facts title="Source pattern" lines={[detail.rule.sourceProvider, transferRuleAccount(detail.rule.sourceAccountNumber),
            detail.rule.sourceDescription, detail.rule.sourceCategory]} />
          <Facts title="Destination pattern" lines={[detail.rule.destinationProvider, transferRuleAccount(detail.rule.destinationAccountNumber),
            detail.rule.destinationDescription, detail.rule.destinationCategory]} />
          <ActionButton label="Edit transfer rule" variant="secondary" onPress={() => navigation.navigate('TransferRuleForm', { rule: detail.rule })} />
          <ActionButton label="Delete transfer rule" variant="danger" onPress={() => { setError(undefined); setConfirming(true); }} />
        </>}
      </View>
      {detail.kind === 'personal' ? <ConfirmationSheet visible={confirming} title="Delete this transfer rule?"
        subtitle={detail.rule.name + ' · ' + transferRuleType(detail.rule.type)} danger busy={busy} confirmLabel="Delete rule"
        onCancel={() => { if (!flight.current) { setConfirming(false); setError(undefined); } }} onConfirm={() => void remove()}>
        <Text style={[typography.body, { color: colors.muted }]}>This removes the matching rule, not your imported transactions.</Text>
        {error ? <FeedbackNotice title="Couldn’t delete the rule" message={error} /> : null}
      </ConfirmationSheet> : null}
    </Screen>
  );
}

function Facts({ title, lines }: { title: string; lines: Array<string | undefined | null> }) {
  const { colors } = useAppTheme();
  const data = lines.filter(Boolean);
  return (
    <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{title}</Text>
      {data.length ? data.map((line, index) => <Text key={index} style={[typography.body, { color: colors.muted }]}>{line}</Text>)
        : <Text style={[typography.body, { color: colors.muted }]}>Not specified</Text>}
    </Panel>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
