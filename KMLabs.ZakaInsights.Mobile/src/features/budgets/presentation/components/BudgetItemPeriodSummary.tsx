import { ActionButton, Icon } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View } from 'react-native';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { Panel } from '../../../../shared/components/Panel';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { Budget } from '../../models/Budget';
import type { BudgetItem } from '../../models/BudgetItem';
import { formatCurrency, formatDayMonth, formatLongMonth } from '../../viewmodels/budgetFormatting';
import { itemBudgetStatus } from '../../viewmodels/budgetItemOverviewPresentation';

export function BudgetItemPeriodSummary({ period, item, onOpenActions, actionsDisabled, setup = false }: {
  period: Budget;
  item: BudgetItem;
  onOpenActions?: () => void;
  actionsDisabled?: boolean;
  setup?: boolean;
}) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const month = formatLongMonth(period.month);
  const dates = `${formatDayMonth(item.fromDate ?? period.periodStartDate)} – ${formatDayMonth(item.toDate ?? period.periodEndDate)}`;
  const { state, percent, difference, stop } = itemBudgetStatus(item.spentAmount, item.amount, item.isMinimumAmount);
  const warning = state === 'over' || state === 'short';
  const status = state === 'over' ? `${formatCurrency(difference)} over budget`
    : state === 'left' ? `${formatCurrency(difference)} left`
    : state === 'short' ? `${formatCurrency(difference)} below target`
    : item.isMinimumAmount ? 'Target reached' : 'At budget limit';
  const percentText = percent === undefined ? undefined
    : `${percent.toLocaleString('en-ZA', { maximumFractionDigits: 1 })}% ${item.isMinimumAmount ? 'of target' : 'used'}`;

  return <Panel style={styles.panel}>
    <View accessibilityLabel={`Budget period: ${month} · ${dates}${setup && period.isFinalized ? ' · Finalised' : ''}`} accessible style={styles.row}>
      <View style={styles.period}>
        <AppArtwork name="calendar" size={22} />
        <Text style={[typography.segment, styles.wrap, { color: colors.informationText }]}>{month}</Text>
        {setup && period.isFinalized ? <Text style={[typography.captionPill, styles.pill,
          { color: colors.muted, backgroundColor: colors.solidSurfaceRaised }]}>Finalised</Text> : null}
      </View>
      <Text style={[typography.caption, styles.right, { color: colors.muted }]}>{dates}</Text>
    </View>
    <View style={[styles.stats, { borderColor: colors.softBorder }]}>
      <View style={styles.stat}>
        <Text style={[typography.caption, { color: colors.muted }]}>{setup ? item.isMinimumAmount ? 'Minimum target' : 'Budget limit' : item.isSystemGenerated ? 'Amount' : 'Spent'}</Text>
        <Text style={[styles.amount, { color: colors.text }]}>{formatCurrency(setup ? item.amount : item.spentAmount)}</Text>
      </View>
      {!item.isSystemGenerated ? <View style={[styles.stat, styles.budgetStat, { borderColor: colors.softBorder }]}>
        <Text style={[typography.caption, { color: colors.muted }]}>{setup ? 'Frequency' : item.isMinimumAmount ? 'Budget target' : 'Budget limit'}</Text>
        <Text style={[styles.amount, { color: colors.text }]}>{setup ? item.isRecurring ? 'Monthly' : 'Once' : formatCurrency(item.amount)}</Text>
      </View> : null}
    </View>
    {!setup && !item.isSystemGenerated ? <>
      {percent !== undefined || state === 'over' ? <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
        style={[styles.track, { backgroundColor: colors.softBorder }]}>
        {state === 'over' ? <>
          {stop > 0 ? <View style={[styles.bar, { width: `${stop}%`, backgroundColor: colors.informationText }]} /> : null}
          <View style={[styles.bar, { width: `${100 - stop}%`, backgroundColor: colors.error }]} />
          {stop > 0 ? <View style={[styles.marker, { left: `${stop}%`, backgroundColor: colors.text, borderColor: colors.solidSurface }]} /> : null}
        </> : <View style={[styles.bar, { width: `${Math.min(100, Math.max(0, percent ?? 0))}%`,
          backgroundColor: warning ? colors.informationText : colors.positive }]} />}
      </View> : null}
      <View style={styles.row}>
        <Text style={[typography.segment, styles.wrap, { color: warning ? colors.error : colors.positive }]}>{status}</Text>
        {percentText ? <Text style={[typography.caption, styles.right, { color: colors.muted }]}>{percentText}</Text> : null}
      </View>
    </> : null}
    {!setup && onOpenActions ? <ActionButton label="Actions" accessibilityLabel="Budget item actions" appearance="compact" variant="secondary"
      disabled={actionsDisabled} style={[styles.actions, { backgroundColor: colors.informationSurface, borderColor: colors.feedback.info.border }]}
      leading={() => <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
        style={[styles.actionsIcon, { borderColor: colors.informationText }]}>
        <Icon name="more" color={colors.informationText} size={14} />
      </View>}
      onPress={() => { recordInteraction(); onOpenActions(); }} /> : null}
  </Panel>;
}

const styles = StyleSheet.create({
  panel: { gap: spacing.md },
  actions: { alignSelf: 'stretch' },
  actionsIcon: { width: 20, height: 20, borderRadius: radius.round, borderWidth: 1, alignItems: 'center', justifyContent: 'center' },
  row: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', columnGap: spacing.sm, rowGap: spacing.xs },
  period: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.sm, flexShrink: 1 },
  pill: { borderRadius: radius.round, paddingHorizontal: spacing.sm, paddingVertical: 2 },
  wrap: { flexShrink: 1 },
  right: { flexShrink: 1, textAlign: 'right' },
  stats: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.md },
  stat: { flexBasis: 118, flexGrow: 1, flexShrink: 1, gap: spacing.xs },
  budgetStat: { paddingStart: spacing.md, borderStartWidth: StyleSheet.hairlineWidth },
  amount: { ...typography.sectionTitle, fontVariant: ['tabular-nums'] },
  track: { height: 8, borderRadius: radius.round, flexDirection: 'row', alignItems: 'center' },
  bar: { borderRadius: radius.round, height: '100%' },
  marker: { position: 'absolute', width: 4, height: 14, borderWidth: 1, borderRadius: radius.sm, transform: [{ translateX: -2 }] },
});
