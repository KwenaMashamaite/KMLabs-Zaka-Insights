import { InformationHelp, type InformationDocument } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { Budget } from '../../models/Budget';
import { BudgetItem } from '../../models/BudgetItem';
import { formatCurrency } from '../../viewmodels/budgetFormatting';
import { budgetAmounts } from '../../viewmodels/budgetWorkspaceData';
import { BudgetCardMetrics } from './BudgetCardMetrics';

const unallocatedHelp: InformationDocument = {
  title: 'Unallocated transactions',
  introduction: 'This is the total spent during this budget period on transactions that did not match any of your budget items.',
  blocks: [{ type: 'paragraph', text: 'To see which transactions make up this amount, open Unallocated transactions at the bottom of the Budget items list.' }],
};

export function BudgetAllocationCard({ budget, items }: { budget: Budget; items: BudgetItem[] }) {
  const { colors } = useAppTheme();
  const { budgeted, remaining, unallocated } = budgetAmounts(budget, items);
  const percent = budget.amount > 0 ? budgeted / budget.amount * 100 : undefined;
  return (
    <Panel style={styles.card}>
      <BudgetCardMetrics metrics={[
        { label: 'Budgeted', value: formatCurrency(budgeted), weight: 1.25 },
        { label: 'Remaining', value: formatCurrency(remaining), weight: 1.25 },
        { label: 'Allocated', value: percent === undefined ? 'Not available' : percent.toLocaleString('en-ZA', { maximumFractionDigits: 1 }) + '%',
          emphasis: percent === undefined ? colors.muted : percent > 100 ? colors.feedback.warning.foreground : colors.feedback.success.foreground },
      ]} />
      <View style={[styles.unallocated, { borderColor: colors.softBorder }]}>
        <View style={styles.labelRow}>
          <Text style={[typography.body, styles.label, { color: colors.muted }]}>Unallocated transactions</Text>
          <InformationHelp document={unallocatedHelp} subject="unallocated transactions" />
        </View>
        <Text style={[typography.captionPill, styles.amount, { color: colors.informationText }]}>{formatCurrency(unallocated)}</Text>
      </View>
    </Panel>
  );
}

const styles = StyleSheet.create({
  card: { gap: spacing.md },
  unallocated: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, alignItems: 'center',
    borderTopWidth: 1, paddingTop: spacing.sm },
  labelRow: { flexDirection: 'row', alignItems: 'center', flexGrow: 1, flexShrink: 1, gap: spacing.xs },
  label: { flexShrink: 1 },
  amount: { marginLeft: 'auto', fontVariant: ['tabular-nums'] },
});
