import { SuccessFeedback } from '../../../../shared/feedback/SuccessFeedback';
import { useWorkspacePosition } from '../../../../application/navigation/useWorkspacePosition';
import { usePreventRemove } from '@react-navigation/native';
import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { useCallback, useEffect, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../../shared/components/ConfirmationActions';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { SearchField } from '../../../../shared/components/SearchField';
import { Icon, Pill } from 'kmlabs.components.reactnative';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { classifyLoadFailure } from '../../../../shared/feedback/LoadController';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { builtInTransferGuidance, builtInTransferName, transferRuleMatchesSearch, transferMatchRequirements, transferRuleScope, transferRuleType, transferStatementPattern } from '../../viewmodels/transferRuleFormatting';

import { BuiltInTransferRuleCard, PersonalTransferRuleCard, TransferAccountRoute, TransferDirection, TransferProvider, TransferRuleStatus } from '../components/TransferRuleCards';
import { TransactionTabs } from '../components/TransactionTabs';
import { transferAccountKey } from '../../viewmodels/personalTransferDraft';

type ViewProps = NativeStackScreenProps<TransactionStackParamList, 'TransferRules'>;

export function TransferRulesView({ client, navigation, deletedRuleId, deletedRuleName, savedRule }: {
  client: ITransactionsApiClient; navigation: ViewProps['navigation']; deletedRuleId?: number; deletedRuleName?: string; savedRule?: boolean;
}) {
  const [search, setSearch] = useState('');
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
  useEffect(() => { if (savedRule) { setTab('personal'); setSearch(''); } }, [savedRule, setTab]);
  const personal = state.data?.personal.filter(({ id }) => id !== deletedRuleId) ?? [];

  const matching = personal.filter((rule) => transferRuleMatchesSearch(rule, search));
  return (
    <Screen edges={['top', 'left', 'right']} header={<ScreenHeader title="Transfer rules" description="Match money leaving one of your accounts with money arriving in another." />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        <TransactionTabs active="transfers" />
        <PanelTabs label="Transfer rules" value={tab} onChange={setTab}
          options={[
            { value: 'system', label: 'Built-in rules', panel: {
              tone: 'info', message: builtInTransferGuidance,
            } },
            { value: 'personal', label: 'Your rules', panel: {
              tone: 'info', message: 'Use both sides of a past transfer to show the app which transactions to pair.',
            } },
          ]} />
        {tab === 'personal' ? <View style={styles.actions}>
          <View style={styles.flex}><SearchField placeholder="Search rules" value={search} onChangeText={setSearch} /></View>
          <ActionButton label="Add" accessibilityLabel="Add transfer rule" icon="plus" onPress={() => navigation.navigate('TransferRuleForm')} />
        </View> : null}
        {tab === 'personal' && savedRule ? <SuccessFeedback title="Transfer rule saved" onShown={() => navigation.setParams({ savedRule: undefined })} /> : null}
        {tab === 'personal' && deletedRuleName ? <SuccessFeedback title="Transfer rule deleted" message={deletedRuleName + ' · Imported transactions were not deleted.'}
          onShown={() => navigation.setParams({ deletedRuleName: undefined })} /> : null}
        <LoadBoundary state={state} empty={tab === 'personal' ? !matching.length : !state.data?.system.length} loadingLabel="Loading transfer rules" failureTitle="Couldn’t load transfer rules"
          emptyTitle={tab === 'system' ? 'No built-in rules' : search.trim() ? 'No matching rules' : 'No personal transfer rules'} emptyMessage={tab === 'system'
            ? 'The server has not supplied system rules for this account.' : search.trim() ? 'Try another name, bank or account.' : 'Your saved transfer rules will appear here.'} onRetry={refresh}>
          {tab === 'system' ? state.data?.system.map((rule) => (
            <BuiltInTransferRuleCard key={rule.key} rule={rule}
              onPress={() => navigation.navigate('TransferRuleDetail', { kind: 'system', rule })} />
          )) : matching.map((rule) => (
            <PersonalTransferRuleCard key={rule.id} rule={rule}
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
  const loadAccounts = useCallback((signal: AbortSignal) => detail.kind === 'personal' ? client.getAccounts(signal) : Promise.resolve([]), [client, detail.kind]);
  const accounts = useLoadBoundary('transfer-rule-detail-accounts', loadAccounts);
  const accountRefresh = useLoadRefreshControl(accounts.activity, () => { void accounts.refresh(); });
  const accountName = (provider: string, accountNumber: string) => accounts.data?.find((account) =>
    transferAccountKey(account) === transferAccountKey({ provider, accountNumber }))?.name;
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
    <Screen refreshControl={detail.kind === 'personal' ? accountRefresh : undefined}
      header={<ScreenHeader title={detail.kind === 'system' ? builtInTransferName(detail.rule) : rule.name}
        description={detail.kind === 'system'
          ? `See how ${detail.rule.provider.includes('→') ? 'these' : bankProviderPresentation(detail.rule.provider).label} transfers are matched between your accounts.`
          : String(rule.type).toLowerCase() === 'crossbank' || rule.type === 1
            ? 'See which transactions this rule pairs across your banks.'
            : 'See which transactions this rule pairs between your accounts.'}
        onBack={busy ? undefined : navigation.goBack} />}>
      <View style={styles.stack}>
        {detail.kind === 'system' ? <>
          <Panel variant="selected" style={styles.stack}>
            <View style={styles.actions}>
              <View style={styles.flex}><TransferProvider provider={detail.rule.provider} /></View>
              <Pill compact tone="neutral" label="Built-in rule" />
            </View>
            <TransferRuleStatus enabled={detail.rule.isEnabled} />
            <Text style={[typography.caption, { color: colors.muted }]}>
              This rule is read-only. You can turn it {detail.rule.isEnabled ? 'off' : 'on'} in <Text style={styles.bold}>Transfer settings.</Text>
            </Text>
          </Panel>
          <Panel style={styles.stack}>
            <TransferPattern direction="out" pattern={detail.rule.sourcePattern} />
            <View style={{ borderBottomWidth: 1, borderColor: colors.softBorder }} />
            <TransferPattern direction="in" pattern={detail.rule.destinationPattern} />
          </Panel>
          <Panel style={styles.stack}>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>What needs to match</Text>
            {transferMatchRequirements(detail.rule.matchRequirements).map((requirement) => <View key={requirement} style={styles.actions}>
              <Icon name="check" size={16} color={colors.informationText} />
              <Text style={[typography.body, styles.flex, { color: colors.text }]}>{requirement}</Text>
            </View>)}
          </Panel>
        </> : <>
          <Panel variant="selected" style={styles.stack}>
            <View style={styles.actions}>
              <Text accessibilityRole="header" style={[typography.contentHeading, styles.flex, { color: colors.text }]}>
                {transferRuleType(rule.type)}
              </Text>
              <Pill compact tone="neutral" label="Your rule" />
            </View>
            <Text style={[typography.body, { color: colors.muted }]}>Applies to {transferRuleScope(detail.rule).toLowerCase()}.</Text>
            <View style={[styles.actionBar, { borderColor: colors.softBorder }]}>
              <ActionButton label="Delete" accessibilityLabel="Delete transfer rule" variant="danger" icon="trash"
                onPress={() => { setError(undefined); setConfirming(true); }} />
              <ActionButton style={styles.flex} label="Edit rule" icon="edit"
                onPress={() => navigation.navigate('TransferRuleForm', { rule: detail.rule })} />
            </View>
          </Panel>
          <Panel style={styles.stack}>
            <TransferMatch direction="out" provider={detail.rule.sourceProvider} account={detail.rule.sourceAccountNumber}
              name={accountName(detail.rule.sourceProvider, detail.rule.sourceAccountNumber)}
              description={detail.rule.sourceDescription} category={detail.rule.sourceCategory} />
            <View style={{ borderBottomWidth: 1, borderColor: colors.softBorder }} />
            <TransferMatch direction="in" provider={detail.rule.destinationProvider} account={detail.rule.destinationAccountNumber}
              name={accountName(detail.rule.destinationProvider, detail.rule.destinationAccountNumber)}
              description={detail.rule.destinationDescription} category={detail.rule.destinationCategory} />
          </Panel>
        </>}
      </View>
      {detail.kind === 'personal' ? <BottomSheet visible={confirming} title="Delete rule?" dismissible={!busy}
        onClose={() => { if (!flight.current) { setConfirming(false); setError(undefined); } }}
        footer={<SheetConfirmationAction danger busy={busy} confirmLabel="Delete rule" onConfirm={() => void remove()} />}>
        <Panel style={styles.section}>
          <Text style={[typography.body, styles.bold, { color: colors.text }]}>{detail.rule.name}</Text>
          <TransferAccountRoute rule={detail.rule} />
        </Panel>
        <Text style={[typography.body, { color: colors.muted }]}>
          This rule will no longer match transfers on future imports. You can’t undo this action.
        </Text>
        {error ? <FeedbackNotice title="Couldn’t delete the rule" message={error} /> : null}
      </BottomSheet> : null}
    </Screen>
  );
}

function TransferPattern({ direction, pattern }: { direction: 'out' | 'in'; pattern: string }) {
  const { colors } = useAppTheme();
  return <View style={styles.section}>
    <TransferDirection direction={direction} />
    <Text style={[typography.caption, { color: colors.muted }]}>Statement description</Text>
    <Text style={[typography.body, { color: colors.text }]}>{transferStatementPattern(pattern)}</Text>
  </View>;
}

function TransferMatch({ direction, provider, account, name, description, category }: {
  direction: 'out' | 'in'; provider: string; account: string; name?: string; description: string; category: string;
}) {
  const { colors } = useAppTheme();
  return <View style={styles.section}>
    <TransferDirection direction={direction} />
    <TransferProvider provider={provider} account={account} />
    {name ? <Text style={[typography.caption, { color: colors.muted }]}>{name}</Text> : null}
    {[['Description', description], ['Category', category]].map(([label, value]) => <View key={label} style={styles.actions}>
      <Text style={[typography.caption, styles.field, { color: colors.muted }]}>{label}</Text>
      <Text style={[typography.body, styles.flex, { color: colors.text }]}>{value || 'Not specified'}</Text>
    </View>)}
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  section: { gap: spacing.sm },
  actions: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  actionBar: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm,
    borderTopWidth: 1, paddingTop: spacing.md },
  flex: { flex: 1, minWidth: 0 },
  bold: { fontWeight: '700' },
  field: { width: '31%' },
});
