import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { useCallback, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { transferRuleAccount, transferRuleScope, transferRuleType } from '../../viewmodels/transferRuleFormatting';

type ViewProps = NativeStackScreenProps<TransactionStackParamList, 'TransferRules'>;

export function TransferRulesView({ client, navigation }: { client: ITransactionsApiClient; navigation: ViewProps['navigation'] }) {
  const [tab, setTab] = useState<'system' | 'personal'>('system');
  const load = useCallback(async (signal: AbortSignal) => {
    const [system, personal] = await Promise.all([client.getSystemTransferRules(signal), client.getPersonalTransferRules(signal)]);
    return { system, personal };
  }, [client]);
  const state = useLoadBoundary('transfer-rules', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);

  return (
    <Screen edges={['top', 'left', 'right']} header={<ScreenHeader showBrand title="Transfers" subtitle="System and personal matching rules" onBack={navigation.goBack} />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        <SegmentedTabs label="Transfer rules" value={tab} onChange={setTab}
          options={[{ value: 'system', label: 'System' }, { value: 'personal', label: 'Your rules' }]} />
        {tab === 'system' ? <FeedbackNotice title="System rules are read-only" message="Availability follows your transfer settings." tone="info" compact /> : null}
        <LoadBoundary state={state} empty={!state.data?.[tab].length} loadingLabel="Loading transfer rules" failureTitle="Couldn’t load transfer rules"
          emptyTitle={tab === 'system' ? 'No system rules returned' : 'No personal transfer rules'} emptyMessage={tab === 'system'
            ? 'The server has not supplied system rules for this account.' : 'Your saved transfer rules will appear here.'} onRetry={refresh}>
          {tab === 'system' ? state.data?.system.map((rule) => (
            <SheetAction key={rule.key} icon="lock" label={rule.name} hint={`${rule.provider} · ${rule.isEnabled ? 'Enabled' : 'Disabled'}`}
              onPress={() => navigation.navigate('TransferRuleDetail', { kind: 'system', rule })} />
          )) : state.data?.personal.map((rule) => (
            <SheetAction key={rule.id} icon="split" label={rule.name} hint={`${transferRuleType(rule.type)} · ${transferRuleScope(rule)}`}
              onPress={() => navigation.navigate('TransferRuleDetail', { kind: 'personal', rule })} />
          ))}
        </LoadBoundary>
      </View>
    </Screen>
  );
}

export function TransferRuleDetailView({ route, navigation }: NativeStackScreenProps<TransactionStackParamList, 'TransferRuleDetail'>) {
  const { colors } = useAppTheme();
  const detail = route.params;
  const rule = detail.rule;
  return (
    <Screen header={<ScreenHeader title={rule.name} eyebrow="Transfer rule" subtitle={transferRuleType(rule.type)} onBack={navigation.goBack} />}>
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
        </>}
      </View>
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
