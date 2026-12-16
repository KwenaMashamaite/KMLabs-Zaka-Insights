import { ChartProgress } from '../../../../shared/charts/ChartTrack';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { Budget } from '../../models/Budget';
import { BudgetItem } from '../../models/BudgetItem';
import { formatCurrency } from '../../viewmodels/budgetFormatting';
import { budgetAmounts } from '../../viewmodels/budgetWorkspaceData';

export function BudgetAllocationCard({ budget, items }: { budget: Budget; items: BudgetItem[] }) {
  const { colors } = useAppTheme();
  const { budgeted, remaining, unallocated } = budgetAmounts(budget, items);
  const percent = budget.amount > 0 ? budgeted / budget.amount * 100 : undefined;
  return (
    <Panel style={styles.card}>
      <Text style={[typography.compactLabel, { color: colors.muted }]}>AVAILABLE TO BUDGET</Text>
      <Text style={[typography.sectionTitle, { color: colors.text }]}>{formatCurrency(budget.amount)}</Text>
      {percent === undefined ? <Text style={[typography.caption, { color: colors.muted }]}>
        No positive allocation base
      </Text> : <ChartProgress percent={percent} label="Budget allocated"
        valueText={percent.toLocaleString('en-ZA', { maximumFractionDigits: 1 }) + '%'} />}
      <View style={styles.stats}>
        <View style={styles.stat}>
          <Text style={[typography.caption, { color: colors.muted }]}>Budgeted</Text>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{formatCurrency(budgeted)}</Text>
        </View>
        <View style={styles.stat}>
          <Text style={[typography.caption, { color: colors.muted }]}>Remaining</Text>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{formatCurrency(remaining)}</Text>
        </View>
      </View>
      <View style={[styles.stats, styles.unallocated, { borderColor: colors.softBorder }]}>
        <Text style={[typography.body, styles.stat, { color: colors.muted }]}>Unallocated transactions</Text>
        <Text style={[typography.compactLabel, { color: colors.informationText }]}>{formatCurrency(unallocated)}</Text>
      </View>
    </Panel>
  );
}

const styles = StyleSheet.create({
  card: { gap: spacing.sm },
  stats: { flexDirection: 'row', gap: spacing.md, alignItems: 'baseline' },
  stat: { flex: 1 },
  unallocated: { borderTopWidth: 1, paddingTop: spacing.sm },
});
