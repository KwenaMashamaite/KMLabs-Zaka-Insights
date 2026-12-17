import { Pill } from 'kmlabs.components.reactnative';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { Budget } from '../../models/Budget';
import { formatCurrency, formatDate, formatLongMonth } from '../../viewmodels/budgetFormatting';
import { BudgetCardMetrics } from './BudgetCardMetrics';

interface BudgetPeriodCardProps {
  budget: Budget;
  disabled: boolean;
  expanded: boolean;
  onChoose: () => void;
  onCreate?: () => void;
  onEdit?: () => void;
}

export function BudgetPeriodCard({ budget, disabled, expanded, onChoose, onCreate, onEdit }: BudgetPeriodCardProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const month = formatLongMonth(budget.month);
  const dates = `${formatDate(budget.periodStartDate)} – ${formatDate(budget.periodEndDate)}`;

  return (
    <Panel style={styles.card}>
      <View style={styles.header}>
        <Pressable accessibilityRole="button" accessibilityLabel={`Choose budget period, ${month}, ${dates}`}
          accessibilityState={{ disabled, expanded }} disabled={disabled}
          onPress={() => { recordInteraction(); onChoose(); }}
          style={({ pressed }) => [styles.selector, pressed && { backgroundColor: colors.surfaceRaised }]}>
          <ControlIcon name="calendar" color={colors.muted} size={36} />
          <View style={styles.copy}>
            <View style={styles.month}>
              <Text style={[typography.sectionTitle, styles.monthLabel, { color: colors.text }]}>{month}</Text>
              <ControlIcon name="chevron-down" color={colors.text} size={17} />
            </View>
            <Text style={[typography.caption, { color: colors.muted }]}>{dates}</Text>
          </View>
        </Pressable>
        {onCreate && budget.isFinalized ? (
          <View accessibilityLiveRegion="polite"><Pill compact icon="lock" label="Finalised" tone="purple" /></View>
        ) : null}
      </View>
      {onCreate ? (
        <>
          <View style={[styles.details, { borderColor: colors.softBorder }]}>
            <BudgetCardMetrics metrics={[
              { label: 'Budget amount', value: formatCurrency(budget.amount), weight: 1.5 },
              { label: 'Pay day', value: String(budget.payDay) },
            ]} />
          </View>
          {onEdit ? <ActionButton label="Edit period" icon="edit" variant="secondary" disabled={disabled} onPress={onEdit} /> : null}
          <ActionButton label="New period" icon="calendar" disabled={disabled} onPress={onCreate} />
        </>
      ) : null}
    </Panel>
  );
}

const styles = StyleSheet.create({
  card: { gap: spacing.md },
  header: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'flex-start', gap: spacing.sm },
  selector: { flexGrow: 1, flexBasis: 178, minHeight: 48, flexDirection: 'row', alignItems: 'center', gap: spacing.md,
    borderRadius: radius.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  month: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  monthLabel: { flexShrink: 1 },
  details: { borderTopWidth: 1, paddingTop: spacing.md },
});
