import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { InformationHelp } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionRecord } from '../../models/TransactionApiTypes';
import type { TransactionStackParamList } from '../../models/TransactionNavigation';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { describeOverrideHistory, formatOverrideHistoryDate, formatOverrideHistoryTimestamp, groupOverrideHistory } from '../../viewmodels/transactionOverrideHistory';
import { useOverrideHistoryViewModel } from '../../viewmodels/useOverrideHistoryViewModel';
import { TransactionSummaryCard } from '../components/TransactionSummaryCard';

interface OverrideHistoryViewProps {
  client: ITransactionsApiClient;
  navigation: Pick<NativeStackNavigationProp<TransactionStackParamList, 'OverrideHistory'>, 'goBack'>;
  transaction: TransactionRecord;
}

const historyInformation = {
  title: 'About override history',
  introduction: 'The timeline shows changes already applied to this transaction, including when a change was reverted.',
  blocks: [{ type: 'paragraph', text: 'Rules for future imports do not appear here.' }],
} as const;

export function OverrideHistoryView({ client, navigation, transaction }: OverrideHistoryViewProps) {
  const { colors } = useAppTheme();
  const state = useOverrideHistoryViewModel(client, transaction);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const now = new Date();
  const groups = groupOverrideHistory(state.data ?? []);

  return (
    <Screen
      header={<ScreenHeader eyebrow="Transactions" title="Override history" description="Review changes made to this transaction."
        onBack={() => navigation.goBack()} />}
      refreshControl={refreshControl}
    >
      <View style={styles.content}>
        <TransactionSummaryCard transaction={transaction} />
        <View style={styles.section}>
          <View style={styles.sectionHeading}>
            <View style={styles.sectionTitle}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Latest changes</Text>
              <InformationHelp subject="override history" document={historyInformation} />
            </View>
            {groups[0] ? <Text style={[typography.caption, styles.date, { color: colors.muted }]}>{groups[0].day}</Text> : null}
          </View>
          <Text style={[typography.caption, { color: colors.muted }]}>Rules for future imports are excluded.</Text>
        </View>

        <LoadBoundary state={state} loadingLabel="Loading override history" failureTitle="Couldn’t load history"
          empty={groups.length === 0} emptyTitle="No override history"
          emptyMessage="Changes already made to this transaction will appear here."
          onRetry={refresh}>
          <View style={styles.content}>
            {groups.map((group, groupIndex) => (
              <View key={group.entries[0].id} style={styles.section}>
                {groupIndex > 0 ? (
                  <Text accessibilityRole="header" style={[typography.caption, styles.date, { color: colors.muted }]}>{group.day}</Text>
                ) : null}
                <Panel style={styles.timeline}>
                  {group.entries.map((entry, index) => {
                    const change = describeOverrideHistory(entry, transaction);
                    const reverted = entry.newValue == null;
                    const field = entry.field.trim().toLowerCase();
                    const icon = reverted ? 'undo' : field === 'category' ? 'category' : field === 'description' ? 'edit' : 'history';
                    return (
                      <View key={entry.id} style={styles.event}>
                        <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants" style={styles.rail}>
                          {index > 0 ? <View style={[styles.connector, styles.connectorAbove, { backgroundColor: colors.softBorder }]} /> : null}
                          {index < group.entries.length - 1 ? <View style={[styles.connector, styles.connectorBelow, { backgroundColor: colors.softBorder }]} /> : null}
                          <View style={[styles.marker, { backgroundColor: colors.surfaceRaised }]}>
                            <ControlIcon name={icon} size={18} color={reverted ? colors.informationText : colors.muted} />
                          </View>
                        </View>
                        <View style={[styles.eventCopy, index > 0 && styles.divided, { borderColor: colors.softBorder }]}>
                          <View style={styles.eventHeading}>
                            <Text style={[typography.contentHeading, styles.eventTitle, { color: colors.text }]}>{change.label}</Text>
                            <Text accessibilityLabel={formatOverrideHistoryDate(entry.changedAtUtc)}
                              style={[typography.caption, styles.eventTime, { color: colors.muted }]}>{formatOverrideHistoryTimestamp(entry.changedAtUtc, transaction.date, now)}</Text>
                          </View>
                          <Text accessibilityLabel={`Previous value: ${change.previous}. New value: ${change.next}.`}
                            style={[typography.body, { color: colors.muted }]}>
                            {change.previous}<Text style={{ color: colors.informationText }}> → </Text>
                            <Text style={[styles.next, { color: colors.text }]}>{change.next}</Text>
                          </Text>
                        </View>
                      </View>
                    );
                  })}
                </Panel>
              </View>
            ))}
          </View>
        </LoadBoundary>
      </View>
    </Screen>
  );
}

const markerSize = 32;
const styles = StyleSheet.create({
  content: { gap: spacing.md },
  section: { gap: spacing.xs },
  sectionHeading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', columnGap: spacing.sm },
  sectionTitle: { flexDirection: 'row', alignItems: 'center', flexShrink: 1 },
  date: { marginLeft: 'auto', textAlign: 'right' },
  timeline: { paddingVertical: 0 },
  event: { flexDirection: 'row', gap: spacing.md },
  rail: { width: markerSize, alignItems: 'center', flexShrink: 0, paddingTop: spacing.sm },
  connector: { position: 'absolute', width: StyleSheet.hairlineWidth, alignSelf: 'center' },
  connectorAbove: { top: 0, height: spacing.sm + markerSize / 2 },
  connectorBelow: { top: spacing.sm + markerSize / 2, bottom: 0 },
  marker: { height: markerSize, width: markerSize, borderRadius: radius.round, alignItems: 'center', justifyContent: 'center' },
  eventCopy: { flex: 1, minWidth: 0, paddingVertical: spacing.sm, gap: spacing.xs },
  divided: { borderTopWidth: StyleSheet.hairlineWidth },
  eventHeading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', gap: spacing.xs },
  eventTitle: { flexShrink: 1 },
  eventTime: { marginLeft: 'auto', textAlign: 'right', fontVariant: ['tabular-nums'] },
  next: { fontWeight: '700' },
});
