import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { ErrorState } from '../../../shared/feedback/ErrorState';
import { ReactNode, useState } from 'react';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ControlIcon, ControlIconName } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadSnapshot } from '../../../shared/feedback/LoadController';
import { LoadingSkeleton } from '../../../shared/feedback/LoadingSkeleton';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { formatMoney } from '../../transactions/viewmodels/transactionFormatting';
import { HomeActivityItem, HomeBalance, HomeCashFlow } from '../models/homeFinancialData';
import { homeEmptyPanels } from './homeEmptyPanels';

interface PanelStateProps<T> {
  state: LoadSnapshot<T>;
  onRetry: () => void;
  label: string;
  children: (data: T) => ReactNode;
}

function PanelState<T>({ state, onRetry, label, children }: PanelStateProps<T>) {
  if (state.data === undefined && !state.failure) {
    return <LoadingSkeleton label={'Loading ' + label} rows={1} />;
  }

  return (
    <View style={styles.content}>
      {state.failure ? state.data === undefined
        ? <ErrorState error={state.failure} title={'Couldn’t load ' + label} busy={state.activity !== 'idle'} onRetry={onRetry} />
        : <ErrorNotice error={state.failure} title={'Couldn’t refresh ' + label} retained busy={state.activity !== 'idle'} onRetry={onRetry} />
        : null}
      {state.data !== undefined ? children(state.data) : null}
    </View>
  );
}

function EmptyPanel({ icon, title, description }: { icon: ControlIconName; title: string; description: string }) {
  const { colors } = useAppTheme();
  return (
    <Panel>
      <View style={styles.emptyRow}>
        <View style={[styles.emptyIcon, { backgroundColor: colors.surfaceRaised }]}>
          <ControlIcon name={icon} color={colors.muted} size={18} />
        </View>
        <View style={styles.emptyCopy}>
          <Text style={[styles.emptyTitle, { color: colors.text }]}>{title}</Text>
          <Text style={[typography.body, { color: colors.muted }]}>{description}</Text>
        </View>
      </View>
    </Panel>
  );
}

function displayDate(date: string) {
  return new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' })
    .format(new Date(date.slice(0, 10) + 'T12:00:00Z'));
}

export function HomeBalancePanel({ state, onRetry }: { state: LoadSnapshot<HomeBalance>; onRetry: () => void }) {
  const { colors } = useAppTheme();
  const [showEarlier, setShowEarlier] = useState(false);
  return (
    <PanelState state={state} onRetry={onRetry} label="balance">
      {(balance) => (
        <Panel style={styles.balancePanel}>
          <Text style={[typography.compactLabel, { color: colors.muted }]}>Latest reported balance</Text>
          <Text accessibilityRole="header" style={[styles.balanceTitle, { color: colors.text }]}>
            {balance.total === null ? homeEmptyPanels.balance.title : formatMoney(balance.total)}
          </Text>
          {balance.total !== null && balance.latestStatementDate ? (
            <Text style={[typography.body, { color: colors.muted }]}>
              {displayDate(balance.latestStatementDate)} · {balance.reportedCount} of {balance.accountCount} cash accounts
            </Text>
          ) : (
            <Text style={[typography.body, { color: colors.muted }]}>
              {balance.hasAccounts ? 'No dated cash account balances are available.' : homeEmptyPanels.balance.description}
            </Text>
          )}
          {balance.earlierBalances.length ? (
            <View style={[styles.earlierGroup, { borderTopColor: colors.softBorder }]}>
              <Pressable accessibilityRole="button" accessibilityState={{ expanded: showEarlier }}
                onPress={() => setShowEarlier((previous) => !previous)}
                style={({ pressed }) => [styles.earlierAction, pressed && styles.earlierPressed]}>
                <Text style={[typography.body, styles.earlierLabel, { color: colors.text }]}>Earlier statement balances</Text>
                <View style={showEarlier ? styles.earlierExpanded : undefined}>
                  <ControlIcon name="chevron-down" color={colors.muted} size={16} />
                </View>
              </Pressable>
              {showEarlier ? (
                <View style={styles.content}>
                  <Text style={[typography.caption, { color: colors.muted }]}>Not included in the latest total.</Text>
                  {balance.earlierBalances.map((group) => (
                    <Text key={group.date} style={[typography.body, { color: colors.muted }]}>
                      {displayDate(group.date)} · {group.accountCount} {group.accountCount === 1 ? 'account' : 'accounts'} · {formatMoney(group.total)}
                    </Text>
                  ))}
                </View>
              ) : null}
            </View>
          ) : null}
        </Panel>
      )}
    </PanelState>
  );
}

export function HomeCashFlowPanel({ state, onRetry }: { state: LoadSnapshot<HomeCashFlow>; onRetry: () => void }) {
  const { colors } = useAppTheme();
  return (
    <View style={styles.section}>
      <Text accessibilityRole="header" style={[styles.sectionTitle, { color: colors.text }]}>Cash flow</Text>
      <PanelState state={state} onRetry={onRetry} label="cash flow">
        {(flow) => flow.period === null ? (
          <EmptyPanel {...homeEmptyPanels.cashFlow} />
        ) : flow.moneyIn === null && flow.moneyOut === null && flow.net === null ? (
          <EmptyPanel icon="chart" title="Cash flow unavailable" description="A statement summary is not available for this period." />
        ) : (
          <Panel style={styles.content}>
            <Text style={[typography.caption, { color: colors.muted }]}>
              {displayDate(flow.period.fromDate)} – {displayDate(flow.period.toDate)}
            </Text>
            <View style={styles.metrics}>
              <Metric label="Money in" value={flow.moneyIn} positive />
              <Metric label="Money out" value={flow.moneyOut} />
            </View>
            <View style={[styles.net, { borderTopColor: colors.softBorder }]}>
              <Metric label="Net movement" value={flow.net} />
            </View>
            {flow.partial ? (
              <Text style={[typography.caption, { color: colors.muted }]}>
                {flow.period.completeCount < flow.period.accountCount
                  ? 'Full-period coverage confirmed for ' + flow.period.completeCount + ' of ' + flow.period.accountCount + ' accounts.'
                  : 'Some transactions have no reported amount.'}
              </Text>
            ) : null}
            {flow.moneyIn === null || flow.moneyOut === null || flow.net === null ? (
              <Text style={[typography.caption, { color: colors.muted }]}>Some totals were not reported.</Text>
            ) : null}
          </Panel>
        )}
      </PanelState>
    </View>
  );
}

function Metric({ label, value, positive = false }: { label: string; value: number | null; positive?: boolean }) {
  const { colors } = useAppTheme();
  return (
    <View style={styles.metric}>
      <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
      <Text style={[styles.metricValue, { color: positive && value !== null && value > 0 ? colors.positive : colors.text }]}>
        {formatMoney(value)}
      </Text>
    </View>
  );
}

export function HomeRecentPanel({ state, onRetry }: { state: LoadSnapshot<HomeActivityItem[]>; onRetry: () => void }) {
  const { colors } = useAppTheme();
  return (
    <View style={styles.section}>
      <Text accessibilityRole="header" style={[styles.sectionTitle, { color: colors.text }]}>Recent activity</Text>
      <PanelState state={state} onRetry={onRetry} label="recent activity">
        {(items) => items.length === 0 ? <EmptyPanel {...homeEmptyPanels.recentActivity} /> : (
          <Panel style={styles.content}>
            {items.map((item, index) => (
              <View key={item.key} style={[styles.activityRow, index > 0 && styles.divider, { borderTopColor: colors.softBorder }]}>
                <BankProviderIcon provider={item.provider} />
                <View style={styles.emptyCopy}>
                  <Text style={[styles.emptyTitle, { color: colors.text }]}>{item.description}</Text>
                  <Text style={[typography.caption, { color: colors.muted }]}>
                    {displayDate(item.date)} · {bankProviderPresentation(item.provider).label}{item.isTransfer ? ' · Internal transfer' : ''}
                  </Text>
                </View>
                <Text style={[styles.amount, { color: item.amount !== null && item.amount > 0 ? colors.positive : colors.text }]}>
                  {item.amount === null ? 'Unavailable' : (item.amount > 0 ? '+' : '') + formatMoney(item.amount)}
                </Text>
              </View>
            ))}
          </Panel>
        )}
      </PanelState>
    </View>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.sm },
  balancePanel: { borderRadius: radius.xl, gap: spacing.sm, padding: spacing.screen },
  balanceTitle: { ...typography.screenTitle, fontVariant: ['tabular-nums'] },
  earlierGroup: { borderTopWidth: StyleSheet.hairlineWidth },
  earlierAction: { minHeight: 44, flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  earlierLabel: { flexShrink: 1 },
  earlierPressed: { opacity: 0.75 },
  earlierExpanded: { transform: [{ rotate: '180deg' }] },
  section: { gap: spacing.md, marginTop: spacing.xl },
  sectionTitle: { ...typography.sectionTitle },
  emptyRow: { alignItems: 'flex-start', flexDirection: 'row', gap: spacing.md },
  emptyIcon: { alignItems: 'center', borderRadius: radius.md, height: 36, justifyContent: 'center', width: 36 },
  emptyCopy: { flex: 1, gap: spacing.xs, minWidth: 0 },
  emptyTitle: { ...typography.contentHeading },
  metrics: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  metric: { flexGrow: 1, flexShrink: 1, minWidth: 100, gap: spacing.xs },
  metricValue: { ...typography.contentHeading },
  net: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  activityRow: { alignItems: 'center', flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  divider: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  amount: { ...typography.contentHeading, flexShrink: 1 },
});
