import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { BudgetPeriodOption } from '../../models/BudgetPeriodOption';
import { formatDayMonth, formatLongMonth } from '../../viewmodels/budgetFormatting';
import { getBudgetKey } from '../../viewmodels/useBudgetsOverviewViewModel';

interface BudgetPeriodSheetProps {
  budgets: BudgetPeriodOption[];
  onClose: () => void;
  onSelect: (value: string) => void;
  selected: string;
  visible: boolean;
}

export function BudgetPeriodSheet({ budgets, onClose, onSelect, selected, visible }: BudgetPeriodSheetProps) {
  const { colors } = useAppTheme();
  return (
    <BottomSheet visible={visible} title="Choose budget period" subtitle="Periods are determined by your configured pay day." onClose={onClose}>
      <View style={styles.list}>
        {budgets.map((budget) => {
          const key = getBudgetKey(budget);
          const active = selected === key;
          const dates = `${formatDayMonth(budget.periodStartDate)} – ${formatDayMonth(budget.periodEndDate)}`;
          return (
            <Pressable key={key} accessibilityRole="radio" accessibilityState={{ checked: active }}
              accessibilityLabel={`${formatLongMonth(budget.month)}, ${dates}${budget.isFinalized ? ', finalized' : ''}`}
              onPress={() => { onClose(); if (!active) onSelect(key); }}
              style={({ pressed }) => [styles.option, { backgroundColor: active || pressed ? colors.surfaceRaised : colors.surface,
                borderColor: active ? colors.border : colors.softBorder }]}>
              <ControlIcon name="budgets" color={colors.muted} />
              <View style={styles.copy}>
                <Text style={[typography.contentHeading, { color: colors.text }]}>{formatLongMonth(budget.month)}</Text>
                <Text style={[typography.caption, { color: colors.muted }]}>{dates}{budget.isFinalized ? ' · Finalized' : ''}</Text>
              </View>
              <SelectionMark selected={active} />
            </Pressable>
          );
        })}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  list: { gap: spacing.sm },
  option: { minHeight: 54, flexDirection: 'row', alignItems: 'center', gap: spacing.md, padding: spacing.md, borderRadius: radius.md, borderWidth: 1 },
  copy: { flex: 1 },
});
