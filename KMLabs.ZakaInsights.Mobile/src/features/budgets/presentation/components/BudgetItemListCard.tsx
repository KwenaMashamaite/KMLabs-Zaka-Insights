import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ChartTrack } from '../../../../shared/charts/ChartTrack';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { FinancialDataRow } from '../../../../shared/components/FinancialDataRow';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { BudgetItem } from '../../models/BudgetItem';
import { isOtherIncome, isUnallocated } from '../../viewmodels/budgetWorkspaceData';
import { budgetItemCardPresentation } from '../../viewmodels/budgetItemCardPresentation';
import { formatCurrency } from '../../viewmodels/budgetFormatting';
import { BudgetItemIcon } from './BudgetItemIcon';

export function BudgetItemListCard({ item, onPress }: { item: BudgetItem; onPress: () => void }) {
  const { colors } = useAppTheme();
  const state = budgetItemCardPresentation(item);
  const details = isOtherIncome(item) ? 'Income outside salary'
    : isUnallocated(item) ? 'Transactions outside a budget item' : undefined;
  const statusColor = state ? colors.feedback[state.tone].foreground : colors.text;
  const percent = state?.progress == null ? null
    : (100 * item.spentAmount / item.amount).toLocaleString('en-ZA', { maximumFractionDigits: 1 }) + '%';
  const limitLabel = item.isMinimumAmount ? 'Minimum target' : 'Maximum limit';
  const badges = [item.isSystemGenerated ? 'System' : null, item.isRecurring ? 'Recurring' : null];

  return <Pressable accessibilityRole="button" onPress={onPress}
    style={({ pressed }) => pressed && styles.pressed}>
    <Panel style={styles.card}>
      <View style={styles.header}>
        <BudgetItemIcon icon={item.icon} size={40} />
        <Text style={[typography.contentHeading, styles.title, { color: colors.text }]}>{item.name}</Text>
        <ControlIcon name="chevron-right" color={colors.muted} size={16} />
      </View>
      <View>
        {state ? <FinancialDataRow label={limitLabel} value={formatCurrency(item.amount)} separator={false} /> : null}
        <FinancialDataRow label={item.isSystemGenerated ? 'Amount' : 'Spent'} value={formatCurrency(item.spentAmount)}
          separator={Boolean(state)} emphasized />
        {state ? <FinancialDataRow label={state.differenceLabel} value={formatCurrency(state.difference)} /> : null}
      </View>
      {state ? <>
        <Text style={[typography.compactLabel, { color: statusColor }]}>
          {state.status}{percent === null ? '' : ' · ' + percent + (item.isMinimumAmount ? ' of minimum' : ' used')}
        </Text>
        {state.progress !== null ? <ChartTrack percent={state.progress} color={statusColor} /> : null}
      </> : null}
      <View style={styles.metadata}>
        <Text style={[typography.caption, styles.metadataText, { color: colors.muted }]}>
          {item.transactionCount} {item.transactionCount === 1 ? 'transaction' : 'transactions'}{details ? ' · ' + details : ''}
        </Text>
        {badges.map((badge) => badge ? (
          <View key={badge} style={[styles.statusPill, { backgroundColor: colors.surfaceRaised, borderColor: colors.softBorder }]}>
            <Text style={[typography.captionPill, { color: colors.text }]}>{badge}</Text>
          </View>
        ) : null)}
      </View>
    </Panel>
  </Pressable>;
}

const styles = StyleSheet.create({
  card: { gap: spacing.xs, padding: spacing.md },
  header: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  title: { flex: 1, minWidth: 0 },
  metadata: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.xs },
  metadataText: { flexShrink: 1 },
  statusPill: { borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.round, paddingHorizontal: spacing.sm, paddingVertical: spacing.xs },
  pressed: { opacity: 0.76 },
});
