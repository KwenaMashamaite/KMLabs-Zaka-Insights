import { useState } from 'react';
import { Pressable, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import type { BudgetPeriodHealth } from '../../viewmodels/budgetPeriodHealth';
import { formatCurrency } from '../../viewmodels/budgetFormatting';

export const formatHealthMoney = (cents: number) => formatCurrency(cents / 100);
const percent = new Intl.NumberFormat('en-ZA', { minimumFractionDigits: 0, maximumFractionDigits: 1 });
const formatPercent = (number: number) => percent.format(number) + '%';

export function BudgetHealthSummary({ health }: { health: BudgetPeriodHealth }) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const recordInteraction = useSessionInteraction();
  const [info, setInfo] = useState(false);
  const stacked = width < 365 || fontScale > 1.25;
  const red = colors.feedback.error;
  const green = colors.feedback.success;
  const { net, offsetPercent } = health;
  const tone = net > 0 ? red : net < 0 ? green : colors.feedback.info;
  const heading = net > 0 ? 'Over budget by' : net < 0 ? 'Under budget by' : 'On budget';
  const offsetCopy = offsetPercent === null ? 'No items went over budget.'
    : health.underspend === 0 ? 'No underspend offset the overspend.'
    : health.underspend >= health.overspend ? 'Underspending covered all of the overspend.'
    : `Other items offset ${formatPercent(offsetPercent)} of the overspend.`;

  return <>
    <Panel style={styles.summary}>
      <View style={styles.heading}>
        <Text accessibilityRole="header" style={[typography.contentHeading, styles.label, { color: colors.text }]}>{heading}</Text>
        <Pressable accessibilityRole="button" accessibilityLabel="How the totals balance out"
          hitSlop={8} onPress={() => { recordInteraction(); setInfo(true); }} style={styles.help}>
          <ControlIcon name="info" size={19} color={colors.muted} />
        </Pressable>
      </View>
      <View style={styles.heading}>
        <Text style={[typography.display, styles.net, { color: net === 0 ? colors.text : tone.foreground }]}>
          {formatHealthMoney(Math.abs(net))}
        </Text>
        {health.percent !== null ? <View style={[styles.percent, { backgroundColor: tone.surface }]}>
          {net !== 0 ? <View style={net > 0 ? styles.arrowUp : styles.arrowDown}>
            <ControlIcon name="arrow-up" size={16} color={tone.foreground} />
          </View> : null}
          <Text style={[typography.captionPill, { color: tone.foreground }]}>{formatPercent(health.percent)}</Text>
        </View> : null}
      </View>
      <Text style={[typography.body, { color: colors.muted }]}>
        {formatHealthMoney(health.spent)} spent on a {formatHealthMoney(health.planned)} budget
      </Text>
      <View style={[styles.metrics, stacked && styles.stacked, { borderColor: colors.softBorder }]}>
        <HealthMetric label="Overspend" amount={health.overspend} over />
        <View style={[styles.divider, stacked && styles.horizontalDivider, { backgroundColor: colors.softBorder }]} />
        <HealthMetric label="Underspend" amount={health.underspend} />
      </View>
      {offsetPercent !== null ? <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
        style={[styles.track, { backgroundColor: colors.softBorder }]}>
        {offsetPercent > 0 ? <View style={[styles.fill, { flex: offsetPercent, backgroundColor: green.foreground }]} /> : null}
        {offsetPercent < 100 ? <View style={[styles.fill, { flex: 100 - offsetPercent, backgroundColor: red.foreground }]} /> : null}
      </View> : null}
      <Text style={[typography.caption, { color: colors.muted }]}>{offsetCopy}</Text>
    </Panel>
    {info ? <BottomSheet visible title="How the totals balance out" onClose={() => setInfo(false)}
      subtitle="Each item is compared with its own budget. Unallocated spending counts as overspend.">
      <Panel style={styles.sheetPanel}>
        <EquationRow label="Total overspend" value={formatHealthMoney(health.overspend)} />
        <EquationRow label="Total underspend" value={formatHealthMoney(health.underspend > 0 ? -health.underspend : 0)} color={green.foreground} />
        <View style={[styles.equationResult, { borderColor: colors.softBorder }]}>
          <EquationRow label={heading} value={formatHealthMoney(Math.abs(net))} color={net === 0 ? colors.text : tone.foreground} strong />
        </View>
      </Panel>
      <Text style={[typography.caption, styles.sheetNote, { color: colors.muted }]}>
        This compares spending with the amounts planned for the listed items, not whether a minimum goal was met.
      </Text>
    </BottomSheet> : null}
  </>;
}

function HealthMetric({ label, amount, over = false }: { label: string; amount: number; over?: boolean }) {
  const { colors } = useAppTheme();
  const tone = over ? colors.feedback.error : colors.feedback.success;
  return <View style={styles.metric}>
    <View style={[styles.metricIcon, { backgroundColor: tone.surface }]}>
      <View style={over ? styles.arrowUp : styles.arrowDown}><ControlIcon name="arrow-up" size={20} color={tone.foreground} /></View>
    </View>
    <View style={styles.metricCopy}>
      <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
      <Text style={[typography.contentHeading, styles.amount, { color: colors.text }]}>{formatHealthMoney(amount)}</Text>
    </View>
  </View>;
}

function EquationRow({ label, value, color, strong = false }: { label: string; value: string; color?: string; strong?: boolean }) {
  const { colors } = useAppTheme();
  return <View style={styles.equationRow}>
    <Text style={[strong ? typography.contentHeading : typography.body, styles.label, { color: colors.text }]}>{label}</Text>
    <Text style={[typography.contentHeading, styles.amount, styles.equationValue, { color: color ?? colors.text }]}>{value}</Text>
  </View>;
}

const styles = StyleSheet.create({
  summary: { gap: spacing.sm },
  heading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: spacing.xs },
  label: { flex: 1, minWidth: 72, flexShrink: 1 },
  help: { width: 32, minHeight: 32, alignItems: 'center', justifyContent: 'center' },
  net: { fontVariant: ['tabular-nums'], flexShrink: 1 },
  percent: { borderRadius: radius.round, paddingVertical: spacing.xs, paddingHorizontal: spacing.sm, flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  metrics: { flexDirection: 'row', borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.md, marginVertical: spacing.xs, gap: spacing.sm },
  stacked: { flexDirection: 'column' },
  metric: { flex: 1, minWidth: 0, flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  metricCopy: { flex: 1, minWidth: 0, gap: 2 },
  metricIcon: { width: 32, height: 32, borderRadius: radius.sm, alignItems: 'center', justifyContent: 'center' },
  divider: { width: StyleSheet.hairlineWidth, alignSelf: 'stretch' },
  horizontalDivider: { width: '100%', height: StyleSheet.hairlineWidth },
  arrowUp: { transform: [{ rotate: '45deg' }] },
  arrowDown: { transform: [{ rotate: '-135deg' }] },
  amount: { fontVariant: ['tabular-nums'] },
  track: { height: 9, flexDirection: 'row', overflow: 'hidden', borderRadius: radius.round, gap: 2 },
  fill: { height: '100%', borderRadius: radius.round },
  sheetPanel: { gap: spacing.sm },
  sheetNote: { marginTop: spacing.sm },
  equationRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', gap: spacing.xs },
  equationValue: { marginLeft: 'auto', textAlign: 'right' },
  equationResult: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
});
