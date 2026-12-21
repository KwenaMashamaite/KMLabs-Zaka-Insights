import { InformationHelp, type InformationDocument } from 'kmlabs.components.reactnative';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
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

interface BudgetAllocationCardProps {
  budget: Budget;
  items: BudgetItem[];
  finalizeDisabled?: boolean;
  onFinalize?: () => void;
  deleteDisabled?: boolean;
  onDelete?: () => void;
}

export function BudgetAllocationCard({ budget, items, finalizeDisabled = false, onFinalize, deleteDisabled = false, onDelete }: BudgetAllocationCardProps) {
  const { colors } = useAppTheme();
  const [finalizeFocused, setFinalizeFocused] = useState(false);
  const [deleteFocused, setDeleteFocused] = useState(false);
  const recordInteraction = useSessionInteraction();
  const tone = colors.feedback.info;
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
      {onFinalize ? <Pressable accessibilityRole="button" accessibilityLabel="Finalize budget" accessibilityState={{ disabled: finalizeDisabled }}
        disabled={finalizeDisabled} onFocus={() => setFinalizeFocused(true)} onBlur={() => setFinalizeFocused(false)}
        onPress={() => { if (!finalizeDisabled) { recordInteraction(); onFinalize(); } }}
        style={({ pressed }) => [styles.finalize, {
          backgroundColor: tone.surface, borderColor: finalizeFocused ? tone.foreground : tone.border,
          opacity: finalizeDisabled ? 0.5 : pressed ? 0.78 : 1,
        }]}>
        <ControlIcon name="check-circle" color={tone.foreground} size={20} />
        <Text style={[typography.button, styles.finalizeLabel, { color: tone.foreground }]}>Finalize budget</Text>
      </Pressable> : null}
      {onDelete && !budget.isFinalized ? <Pressable accessibilityRole="button" accessibilityLabel="Delete budget" accessibilityState={{ disabled: deleteDisabled }}
        disabled={deleteDisabled} onFocus={() => setDeleteFocused(true)} onBlur={() => setDeleteFocused(false)}
        onPress={() => { if (!deleteDisabled) { recordInteraction(); onDelete(); } }}
        style={({ pressed }) => [styles.finalize, {
          backgroundColor: colors.feedback.error.surface,
          borderColor: deleteFocused ? colors.feedback.error.foreground : colors.feedback.error.border,
          opacity: deleteDisabled ? 0.5 : pressed ? 0.78 : 1,
        }]}>
        <ControlIcon name="trash" color={colors.feedback.error.foreground} size={20} />
        <Text style={[typography.button, styles.finalizeLabel, { color: colors.feedback.error.foreground }]}>Delete budget</Text>
      </Pressable> : null}
    </Panel>
  );
}

const styles = StyleSheet.create({
  card: { gap: spacing.md },
  finalize: { alignSelf: 'stretch', minHeight: 48, flexDirection: 'row', alignItems: 'center', justifyContent: 'center',
    borderRadius: radius.md, borderWidth: 1, paddingHorizontal: spacing.md, paddingVertical: spacing.sm, gap: spacing.sm },
  finalizeLabel: { flexShrink: 1, textAlign: 'center' },
  unallocated: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, alignItems: 'center',
    borderTopWidth: 1, paddingTop: spacing.sm },
  labelRow: { flexDirection: 'row', alignItems: 'center', flexGrow: 1, flexShrink: 1, gap: spacing.xs },
  label: { flexShrink: 1 },
  amount: { marginLeft: 'auto', fontVariant: ['tabular-nums'] },
});
