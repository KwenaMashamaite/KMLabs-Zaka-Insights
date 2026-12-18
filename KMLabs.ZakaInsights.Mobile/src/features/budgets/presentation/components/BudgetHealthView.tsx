import { useWorkspacePosition } from '../../../../application/navigation/useWorkspacePosition';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { BudgetItem } from '../../models/BudgetItem';
import { budgetPeriodHealth, type BudgetHealthSide } from '../../viewmodels/budgetPeriodHealth';
import { BudgetHealthSummary, formatHealthMoney } from './BudgetHealthSummary';
import { BudgetItemIcon } from './BudgetItemIcon';

const sides: { value: BudgetHealthSide; label: string }[] = [
  { value: 'over', label: 'Over budget' },
  { value: 'under', label: 'Under budget' },
];

export function BudgetHealthView({ items }: { items: BudgetItem[] }) {
  const { colors } = useAppTheme();
  const [selection, select] = useWorkspacePosition<BudgetHealthSide | undefined>('healthImpact', undefined);
  const health = budgetPeriodHealth(items);
  const side = selection ?? (health.overspend > 0 || health.underspend === 0 ? 'over' : 'under');
  const rows = health.impact[side];
  const ink = (side === 'over' ? colors.feedback.error : colors.feedback.success).foreground;

  if (!health.hasData) return <FeedbackNotice title="No budget health to show"
    message="Add budget items or import spending for this period to see how it compares with your plan." tone="info" variant="panel" />;

  return <View style={styles.stack}>
    <BudgetHealthSummary health={health} />
    <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Impact by item</Text>
    <SegmentedTabs label="Impact by item" options={sides} value={side} onChange={select} />
    {rows.length ? <Panel>
      {rows.map((item, index) => <View key={item.id}
        accessible accessibilityLabel={`${item.name}, ${formatHealthMoney(item.actual)} spent, ${item.unallocated ? 'not budgeted' : formatHealthMoney(item.planned) + ' budgeted'}, ${formatHealthMoney(Math.abs(item.variance))} ${side === 'over' ? 'over' : 'under'} budget`}
        style={[styles.impact, index > 0 && { borderTopWidth: StyleSheet.hairlineWidth, borderTopColor: colors.softBorder }]}>
        <View style={[styles.tile, { backgroundColor: colors.surfaceRaised, borderColor: colors.softBorder }]}>
          <BudgetItemIcon icon={item.icon} size={30} />
        </View>
        <View style={styles.copy}>
          <View style={styles.itemHeading}>
            <Text style={[typography.contentHeading, styles.name, { color: colors.text }]}>{item.name}</Text>
            <Text style={[typography.compactLabel, styles.variance, { color: ink }]}>{formatHealthMoney(Math.abs(item.variance))}</Text>
          </View>
          <Text style={[typography.caption, { color: colors.muted }]}>
            {formatHealthMoney(item.actual)} spent · {item.unallocated ? 'Not budgeted' : formatHealthMoney(item.planned) + ' budgeted'}
          </Text>
        </View>
      </View>)}
    </Panel> : <FeedbackNotice title={side === 'over' ? 'No items over budget' : 'No items under budget'}
      message="No items fall into this group for the selected period." tone="info" variant="panel" />}
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  impact: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingVertical: spacing.sm },
  tile: { borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.sm, padding: 3, flexShrink: 0 },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  itemHeading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', gap: spacing.xs },
  name: { flex: 1, minWidth: 70, flexShrink: 1 },
  variance: { marginLeft: 'auto', textAlign: 'right', fontVariant: ['tabular-nums'] },
});
