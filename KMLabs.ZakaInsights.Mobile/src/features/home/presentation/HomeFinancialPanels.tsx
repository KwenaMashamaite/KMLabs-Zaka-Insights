import { ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ControlIcon, ControlIconName } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { FeedbackNotice, loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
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
      {state.failure ? (
        <FeedbackNotice
          title={state.data === undefined ? 'Couldn’t load ' + label : 'Couldn’t refresh ' + label}
          message={loadFailureCopy(state.failure, state.data !== undefined)}
          tone={state.data === undefined ? 'error' : 'warning'}
          actionLabel="Try again"
          onAction={onRetry}
        />
      ) : null}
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
          <Text style={[typography.caption, { color: colors.muted }]}>{description}</Text>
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
  const content = homeEmptyPanels.balance;
  return (
    <PanelState state={state} onRetry={onRetry} label="balance">
      {(balance) => (
        <Panel style={styles.balancePanel}>
          <View style={styles.balanceHeading}>
            <View style={[styles.balanceIcon, { backgroundColor: colors.informationSurface }]}>
              <ControlIcon name={content.icon} color={colors.informationText} size={16} />
            </View>
            <Text style={[typography.label, { color: colors.muted }]}>
              {balance.total !== null && balance.reportedCount < balance.accountCount ? 'Latest reported balance' : content.label}
            </Text>
          </View>
          <Text accessibilityRole="header" style={[styles.balanceTitle, { color: colors.text }]}>
            {balance.total === null ? content.title : formatMoney(balance.total)}
          </Text>
          <Text style={[typography.caption, { color: colors.muted }]}>
            {balance.total === null
              ? balance.hasAccounts ? 'No dated cash account balances are available.' : content.description
              : balance.reportedCount + ' of ' + balance.accountCount + ' cash accounts · Statement ' +
                displayDate(balance.latestStatementDate!)}
          </Text>
          {balance.earlierBalances.map((group) => (
            <Text key={group.date} style={[typography.caption, { color: colors.muted }]}>
              {'Earlier statement · ' + displayDate(group.date) + ' · ' + group.accountCount +
                (group.accountCount === 1 ? ' account · ' : ' accounts · ') + formatMoney(group.total)}
            </Text>
          ))}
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
                <View style={[styles.emptyIcon, { backgroundColor: colors.surfaceRaised }]}>
                  <ControlIcon name="receipt" color={colors.muted} size={18} />
                </View>
                <View style={styles.emptyCopy}>
                  <Text style={[styles.emptyTitle, { color: colors.text }]}>{item.description}</Text>
                  <Text style={[typography.caption, { color: colors.muted }]}>
                    {displayDate(item.date)}{item.isTransfer ? ' · Internal transfer' : ''}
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
  balanceHeading: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm },
  balanceIcon: { alignItems: 'center', borderRadius: radius.sm, height: 30, justifyContent: 'center', width: 30 },
  balanceTitle: { fontSize: 24, fontWeight: '900', letterSpacing: -0.5, lineHeight: 30 },
  section: { gap: spacing.md, marginTop: spacing.xl },
  sectionTitle: { fontSize: 17, fontWeight: '900' },
  emptyRow: { alignItems: 'flex-start', flexDirection: 'row', gap: spacing.md },
  emptyIcon: { alignItems: 'center', borderRadius: radius.md, height: 36, justifyContent: 'center', width: 36 },
  emptyCopy: { flex: 1, gap: spacing.xs, minWidth: 0 },
  emptyTitle: { ...typography.body, fontWeight: '800' },
  metrics: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  metric: { flexGrow: 1, flexShrink: 1, minWidth: 100, gap: spacing.xs },
  metricValue: { ...typography.body, fontWeight: '800' },
  net: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  activityRow: { alignItems: 'center', flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  divider: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  amount: { ...typography.body, flexShrink: 1, fontWeight: '800' },
});
