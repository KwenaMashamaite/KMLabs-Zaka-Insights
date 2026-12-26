import { Icon } from 'kmlabs.components.reactnative';
import { Pressable, StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import Svg, { Circle } from 'react-native-svg';
import { ChartTrack } from '../../../shared/charts/ChartTrack';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { Panel } from '../../../shared/components/Panel';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { BudgetCardMetrics } from '../../budgets/presentation/components/BudgetCardMetrics';
import { TransactionCategoryArtwork } from '../../transactions/presentation/components/TransactionCategoryBadge';
import type { BudgetReportHistoryRow } from '../models/BudgetReportHistoryRow';
import type { BudgetReportItem, BudgetReportStatus } from '../models/BudgetReportItem';
import type { ReportPeriod } from '../models/ReportPeriod';
import { budgetReportStatus } from '../viewmodels/budgetReportSnapshot';
import { itemVarianceLabel, reportMoney, reportMonth, reportPeriodDates, reportStatusLabel, reportStatusTone, reportUsage, reportVariance } from '../viewmodels/reportPresentation';

export function ReportStatusPill({ label, status }: { label: string; status?: BudgetReportStatus }) {
  const { colors } = useAppTheme();
  const tone = colors.feedback[reportStatusTone(status)];
  return <Text style={[typography.captionPill, styles.pill, { color: tone.foreground, backgroundColor: tone.surface }]}>{label}</Text>;
}

export function ReportPeriodSelector({ period, disabled, expanded, onChoose, onChooseMonth }: {
  period: ReportPeriod; disabled: boolean; expanded: boolean; onChoose: () => void; onChooseMonth: () => void;
}) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  return <Panel style={{ backgroundColor: colors.surfaceRaised, borderColor: colors.feedback.info.border }}>
    <View style={styles.row}>
      <Pressable accessibilityRole="button" accessibilityLabel={'Choose salary period, ' + reportMonth(period.month) + ', ' + reportPeriodDates(period)}
        accessibilityState={{ disabled, expanded }} disabled={disabled} onPress={() => { interact(); onChoose(); }} style={[styles.row, styles.grow]}>
        <AppArtwork name="calendar" size={30} />
        <View style={styles.grow}>
          <Text style={[typography.contentHeading, { color: colors.informationText }]}>{reportMonth(period.month)}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{reportPeriodDates(period)}</Text>
        </View>
        <Icon name="chevronDown" size={17} color={colors.informationText} />
      </Pressable>
      <Pressable accessibilityRole="button" accessibilityLabel="Choose report month" disabled={disabled}
        accessibilityState={{ disabled }} onPress={() => { interact(); onChooseMonth(); }}
        style={[styles.calendar, { borderColor: colors.softBorder }]}>
        <Icon name="calendar" size={24} color={colors.informationText} />
      </Pressable>
    </View>
  </Panel>;
}

/** The progress drawing clamps at the full circle; the displayed percentage stays exact. */
function UsageRing({ target, usage }: { target: number; usage: number }) {
  const { colors } = useAppTheme();
  const circumference = 2 * Math.PI * 43;
  const fraction = target > 0 ? Math.max(0, Math.min(1, usage / 100)) : 0;
  const paint = usage > 100 ? colors.error : colors.feedback.success.foreground;
  const label = reportUsage(target, usage);
  return <View accessible accessibilityLabel={label + (target > 0 ? ' used' : '')} style={styles.ring}>
    <Svg width={108} height={108} viewBox="0 0 100 100">
      <Circle cx={50} cy={50} r={43} stroke={colors.offset} strokeWidth={8} fill="none" />
      {fraction > 0 ? <Circle cx={50} cy={50} r={43} stroke={paint} strokeWidth={8} fill="none"
        strokeLinecap="round" strokeDasharray={[circumference * fraction, circumference]}
        rotation={-90} origin="50,50" /> : null}
    </Svg>
    <View style={styles.ringLabel}><Text style={[typography.contentHeading, { color: colors.text, textAlign: 'center' }]}>{label}</Text>
      {target > 0 ? <Text style={[typography.caption, { color: colors.muted }]}>used</Text> : null}</View>
  </View>;
}

export function ReportSnapshotCard({ target, spent, variance, usage, health, status }: {
  target: number; spent: number; variance: number; usage: number; health?: string; status?: BudgetReportStatus;
}) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  return <Panel style={styles.stack}>
    <View style={[styles.row, (width / fontScale < 305) && { flexWrap: 'wrap' }]}>
      <View style={[styles.grow, { gap: spacing.sm }]}>
        {health ? <ReportStatusPill label={health} status={status} /> : null}
        <Text style={[typography.body, { color: colors.muted }]}>Total spent</Text>
        <Text style={[typography.display, styles.money, { color: colors.text, fontWeight: '800' }]}>{reportMoney(spent)}</Text>
      </View>
      <UsageRing target={target} usage={usage} />
    </View>
    <View style={[styles.divider, { borderColor: colors.softBorder }]}>
      <BudgetCardMetrics metrics={[{ label: 'Target', value: reportMoney(target) }, { label: variance > 0 ? 'Over target' : variance < 0 ? 'Below target' : 'Variance',
        value: reportMoney(Math.abs(variance)), emphasis: variance > 0 ? colors.error : colors.text }]} />
    </View>
  </Panel>;
}

export function ReportItemRows({ rows, disabled, onSelect }: { rows: BudgetReportItem[]; disabled?: boolean; onSelect: (id: number) => void }) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  const { width, fontScale } = useWindowDimensions();
  const compact = width / fontScale < 300;
  return <Panel style={{ gap: 0 }}>
    {rows.map((row, index) => {
      const status = budgetReportStatus(row.status);
      const color = colors.feedback[reportStatusTone(status)].foreground;
      return <Pressable key={row.budgetItemId} accessibilityRole="button" accessibilityLabel={row.name + ', ' + itemVarianceLabel(row)}
        disabled={disabled} accessibilityState={{ disabled }} onPress={() => { interact(); onSelect(row.budgetItemId); }}
        style={({ pressed }) => [styles.itemRow, compact && { flexWrap: 'wrap' }, index > 0 && { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }, pressed && styles.pressed]}>
        <TransactionCategoryArtwork category={row.name} size={35} />
        <View style={styles.grow}>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{row.name}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{reportMoney(row.spent)} of {reportMoney(row.target)}</Text>
        </View>
        <View style={[styles.itemAmount, compact && { maxWidth: '100%' }]}>
          <Text style={[typography.compactLabel, { color, textAlign: 'right', fontVariant: ['tabular-nums'] }]}>{itemVarianceLabel(row)}</Text>
          <Text style={[typography.caption, { color: colors.muted, textAlign: 'right' }]}>{reportUsage(row.target, row.usagePercent)}{row.target > 0 ? (row.isMinimumAmount ? ' of minimum' : ' used') : ''}</Text>
        </View>
        <Icon name="chevronRight" size={16} color={colors.muted} />
      </Pressable>;
    })}
  </Panel>;
}

export function ReportHistoryCard({ row, label, current, disabled, busy, onPress }: {
  row: BudgetReportHistoryRow; label: string; current: boolean; disabled: boolean; busy: boolean; onPress: () => void;
}) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  const status = budgetReportStatus(row.status);
  const { width, fontScale } = useWindowDimensions();
  return <Pressable accessibilityRole="button" accessibilityLabel={'Open budget period, ' + label + ', ' + reportPeriodDates(row)}
    disabled={disabled} accessibilityState={{ disabled, busy }} onPress={() => { interact(); onPress(); }}
    style={({ pressed }) => pressed && styles.pressed}>
    <Panel style={styles.stack}>
      <View style={[styles.row, width / fontScale < 300 && { flexWrap: 'wrap' }]}><View style={styles.grow}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{label}</Text>
        <Text style={[typography.caption, { color: colors.muted }]}>{reportPeriodDates(row)}</Text>
      </View><ReportStatusPill label={reportStatusLabel(status, current)} status={status} />
        <Icon name="chevronRight" size={16} color={colors.muted} /></View>
      <View style={[styles.divider, { borderColor: colors.softBorder }]}>
        <BudgetCardMetrics metrics={[{ label: 'Target', value: reportMoney(row.target) }, { label: 'Spent', value: reportMoney(row.spent) }]} />
      </View>
      {row.target > 0 ? <ChartTrack percent={row.usagePercent} color={row.variance > 0 ? colors.error : colors.feedback.success.foreground} /> : null}
      <View style={[styles.row, { flexWrap: 'wrap' }]}>
        <Text style={[typography.caption, { color: colors.muted }]}>{reportUsage(row.target, row.usagePercent)}{row.target > 0 ? ' used' : ''}</Text>
        <Text style={[typography.compactLabel, { flexShrink: 1, color: row.variance > 0 ? colors.error : colors.text }]}>{reportVariance(row.variance)}</Text>
      </View>
      {busy ? <Text style={[typography.caption, { color: colors.muted }]}>Opening budget period…</Text> : null}
    </Panel>
  </Pressable>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, justifyContent: 'space-between', minHeight: 44 },
  grow: { flex: 1, minWidth: 0 }, money: { fontVariant: ['tabular-nums'] },
  pill: { alignSelf: 'flex-start', flexShrink: 1, borderRadius: radius.round, paddingHorizontal: spacing.sm, paddingVertical: spacing.xs, textAlign: 'center' },
  divider: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.md },
  calendar: { minHeight: 44, minWidth: 44, borderLeftWidth: StyleSheet.hairlineWidth, alignItems: 'center', justifyContent: 'center' },
  ring: { width: 108, height: 108, alignSelf: 'center' }, ringLabel: { position: 'absolute', left: 12, right: 12, top: 12, bottom: 12, alignItems: 'center', justifyContent: 'center' },
  itemRow: { minHeight: 64, flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingVertical: spacing.sm },
  itemAmount: { flexShrink: 1, maxWidth: '40%', alignItems: 'flex-end', gap: spacing.xs },
  pressed: { opacity: 0.75 },
});
