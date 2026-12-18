import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { ErrorState } from '../../../shared/feedback/ErrorState';
import { ReactNode } from 'react';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { ControlIcon, ControlIconName } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { LoadSnapshot } from '../../../shared/feedback/LoadController';
import { LoadingSkeleton } from '../../../shared/feedback/LoadingSkeleton';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { formatMoney } from '../../transactions/viewmodels/transactionFormatting';
import { HomeActivityItem, HomeBalance, HomeCashFlow } from '../models/homeFinancialData';
import { HomeAccountBalanceCard } from './HomeAccountBalanceCard';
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
  return (
    <PanelState state={state} onRetry={onRetry} label="balance">
      {(balance) => <HomeAccountBalanceCard balance={balance} />}
    </PanelState>
  );
}

const rangeDay = new Intl.DateTimeFormat('en-ZA', { day: '2-digit', timeZone: 'UTC' });
const rangeDate = new Intl.DateTimeFormat('en-ZA', { day: '2-digit', month: 'short', year: 'numeric', timeZone: 'UTC' });

function cashFlowPeriodLabel({ fromDate, toDate }: NonNullable<HomeCashFlow['period']>): string {
  const from = new Date(fromDate.slice(0, 10) + 'T12:00:00Z');
  const to = new Date(toDate.slice(0, 10) + 'T12:00:00Z');
  const toLabel = rangeDate.format(to);
  if (fromDate.slice(0, 10) === toDate.slice(0, 10)) return toLabel;
  return (fromDate.slice(0, 7) === toDate.slice(0, 7) ? rangeDay.format(from) : rangeDate.format(from)) + ' – ' + toLabel;
}

export function HomeCashFlowPanel({ state, onRetry }: { state: LoadSnapshot<HomeCashFlow>; onRetry: () => void }) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const stacked = width < 360 || fontScale > 1.25;
  return (
    <View style={styles.section}>
      <View style={styles.sectionHeading}>
        <Text accessibilityRole="header" style={[styles.sectionTitle, { color: colors.text }]}>Cash flow</Text>
        {state.data?.period ? <Text style={[typography.caption, styles.period, { color: colors.muted }]}>
          {cashFlowPeriodLabel(state.data.period)}
        </Text> : null}
      </View>
      <PanelState state={state} onRetry={onRetry} label="cash flow">
        {(flow) => flow.period === null ? (
          <EmptyPanel {...homeEmptyPanels.cashFlow} />
        ) : flow.moneyIn === null && flow.moneyOut === null && flow.net === null ? (
          <EmptyPanel icon="chart" title="Cash flow unavailable" description="A statement summary is not available for this period." />
        ) : (
          <Panel style={styles.flowCard}>
            <View style={styles.net}>
              <Text style={[typography.body, { color: colors.muted }]}>Net movement</Text>
              <Text style={[styles.netValue, { color: flow.net === null || flow.net === 0 ? colors.text
                : flow.net < 0 ? colors.feedback.error.foreground : colors.feedback.success.foreground }]}>
                {formatMoney(flow.net)}
              </Text>
            </View>
            <View style={[styles.metrics, stacked && styles.stackedMetrics]}>
              <FlowMetric label="Money in" value={flow.moneyIn} incoming />
              <View style={[styles.metricDivider, stacked && styles.horizontalDivider, { backgroundColor: colors.softBorder }]} />
              <FlowMetric label="Money out" value={flow.moneyOut} />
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

function FlowMetric({ label, value, incoming = false }: { label: string; value: number | null; incoming?: boolean }) {
  const { colors } = useAppTheme();
  const tone = incoming ? colors.feedback.success : colors.feedback.error;
  return (
    <View style={styles.metric}>
      <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
        style={[styles.metricIcon, { backgroundColor: tone.surface }]}>
        <View style={incoming ? styles.incomingArrow : styles.outgoingArrow}>
          <ControlIcon name="arrow-up" size={22} color={tone.foreground} />
        </View>
      </View>
      <View style={styles.metricCopy}>
        <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
        <Text style={[styles.metricValue, { color: colors.text }]}>{formatMoney(value)}</Text>
      </View>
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
  section: { gap: spacing.md, marginTop: spacing.xl },
  sectionTitle: { ...typography.sectionTitle },
  emptyRow: { alignItems: 'flex-start', flexDirection: 'row', gap: spacing.md },
  emptyIcon: { alignItems: 'center', borderRadius: radius.md, height: 36, justifyContent: 'center', width: 36 },
  emptyCopy: { flex: 1, gap: spacing.xs, minWidth: 0 },
  emptyTitle: { ...typography.contentHeading },
  sectionHeading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', justifyContent: 'space-between', gap: spacing.xs },
  period: { flexShrink: 1, marginLeft: 'auto', textAlign: 'right' },
  flowCard: { gap: spacing.md },
  metrics: { flexDirection: 'row', alignItems: 'stretch', gap: spacing.md },
  stackedMetrics: { flexDirection: 'column' },
  metric: { flex: 1, minWidth: 0, flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  metricIcon: { flexShrink: 0, width: 36, height: 36, borderRadius: radius.md, alignItems: 'center', justifyContent: 'center' },
  metricCopy: { flex: 1, minWidth: 0, gap: spacing.xs },
  incomingArrow: { transform: [{ rotate: '-135deg' }] },
  outgoingArrow: { transform: [{ rotate: '45deg' }] },
  metricDivider: { width: StyleSheet.hairlineWidth },
  horizontalDivider: { height: StyleSheet.hairlineWidth, width: '100%' },
  metricValue: { ...typography.contentHeading, fontVariant: ['tabular-nums'] },
  net: { gap: spacing.xs },
  netValue: { ...typography.display, fontVariant: ['tabular-nums'] },
  activityRow: { alignItems: 'center', flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  divider: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  amount: { ...typography.contentHeading, flexShrink: 1 },
});
