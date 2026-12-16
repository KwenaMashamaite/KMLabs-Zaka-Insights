import { TransactionMatchPanel } from '../components/TransactionMatchPanel';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { formatDate, formatMoney } from '../../viewmodels/transactionFormatting';
import { ledgerAccountSuffix, ledgerAmount, transactionAmountColor } from '../../viewmodels/transactionLedgerPresentation';
import { describeOverrideHistory, formatOverrideHistoryDate } from '../../viewmodels/transactionOverrideHistory';
import { useOverrideHistoryViewModel } from '../../viewmodels/useOverrideHistoryViewModel';

interface OverrideHistoryViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'OverrideHistory'>;
  transaction: TransactionRecord;
}

export function OverrideHistoryView({ client, navigation, transaction }: OverrideHistoryViewProps) {
  const { colors } = useAppTheme();
  const state = useOverrideHistoryViewModel(client, transaction);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const close = () => navigation.goBack();
  const entries = state.data ?? [];
  const name = transaction.nameOverride || transaction.descriptionOverride || transaction.description;
  const amount = ledgerAmount(transaction);
  const signedAmount = amount.amount == null ? '—'
    : (amount.direction === 'in' ? '+' : amount.direction === 'out' ? '−' : '') + formatMoney(amount.amount);

  return (
    <Screen
      header={<ScreenHeader eyebrow="Transactions" title="Override history" description="See which overrides were applied or reverted for this transaction."
        subtitle={name + ' · ' + transaction.provider} onBack={close} />}
      footer={<ActionButton label="Close" onPress={close} />}
      refreshControl={refreshControl}
    >
      <View style={styles.content}>
        <TransactionMatchPanel transaction={transaction} style={styles.summary}>
          <View style={styles.summaryRow}>
            <Text style={[styles.name, { color: colors.text }]}>{name}</Text>
            <Text style={[typography.contentHeading, { color: transactionAmountColor(amount.direction, colors) }]}>{signedAmount}</Text>
          </View>
          <Text style={[typography.caption, { color: colors.muted }]}>
            {[formatDate(transaction.date), transaction.provider, ledgerAccountSuffix(transaction.accountNumber)].filter(Boolean).join(' · ')}
          </Text>
        </TransactionMatchPanel>

        <LoadBoundary state={state} loadingLabel="Loading override history" failureTitle="Couldn’t load history"
          empty={entries.length === 0} emptyTitle="No override history"
          emptyMessage="Changes already made to this transaction will appear here."
          onRetry={refresh} refreshingLabel="Refreshing history…">
          <View style={styles.content}>
            <View style={styles.summary}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Latest changes</Text>
              <Text style={[typography.caption, { color: colors.muted }]}>
                Changes already made to this transaction. Rules for future imports are not shown here.
              </Text>
            </View>
            {entries.map((entry) => {
              const change = describeOverrideHistory(entry, transaction);
              const timestamp = formatOverrideHistoryDate(entry.changedAtUtc);
              return (
                <View key={entry.id} style={styles.entry}>
                  <Panel style={styles.entryHeading}>
                    <View style={[styles.icon, { backgroundColor: colors.surfaceRaised }]}>
                      <ControlIcon name="history" size={18} color={colors.muted} />
                    </View>
                    <View style={styles.entryCopy}>
                      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{change.label}</Text>
                      <Text style={[typography.caption, { color: colors.muted }]}>{timestamp}</Text>
                    </View>
                  </Panel>
                  <View accessible accessibilityLabel={`Previous value: ${change.previous}. New value: ${change.next}.`}
                    style={[styles.values, { backgroundColor: colors.informationSurface }]}>
                    <Text style={[typography.body, { color: colors.informationText }]}>{change.previous} → {change.next}</Text>
                  </View>
                </View>
              );
            })}
          </View>
        </LoadBoundary>
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.md },
  summary: { gap: spacing.xs },
  summaryRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', gap: spacing.sm },
  name: { ...typography.contentHeading, flexGrow: 1, flexShrink: 1 },
  entry: { gap: spacing.xs },
  entryHeading: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  entryCopy: { flex: 1, gap: spacing.xs },
  icon: { height: 32, width: 32, borderRadius: radius.sm, alignItems: 'center', justifyContent: 'center' },
  values: { borderRadius: radius.md, paddingHorizontal: spacing.md, paddingVertical: spacing.sm },
});
