import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { budgetMonthValue } from '../../viewmodels/budgetPeriodRules';

interface BudgetMonthPickerProps {
  value: string;
  onCancel: () => void;
  onSelect: (value: string) => void;
}

export function BudgetMonthPicker({ value, onCancel, onSelect }: BudgetMonthPickerProps) {
  const { colors } = useAppTheme();
  const [year, setYear] = useState(Number(value.slice(0, 4)));
  const [selected, setSelected] = useState(value);

  return (
    <BottomSheet visible title="Select a budget month" onClose={onCancel}
      footer={<SheetActionFooter>
        <ActionButton label="Cancel" variant="secondary" onPress={onCancel} />
        <ActionButton label="Use month" onPress={() => onSelect(selected)} />
      </SheetActionFooter>}>
      <View style={styles.row}>
        <ActionButton label="‹" accessibilityLabel="Previous year" variant="secondary" disabled={year <= 2} onPress={() => setYear(year - 1)} />
        <Text accessibilityRole="header" accessibilityLiveRegion="polite" style={[typography.contentHeading, { color: colors.text }]}>{year}</Text>
        <ActionButton label="›" accessibilityLabel="Next year" variant="secondary" disabled={year >= 9999} onPress={() => setYear(year + 1)} />
      </View>
      <View style={styles.grid}>
        {Array.from({ length: 12 }, (_, index) => {
          const key = budgetMonthValue(year, index + 1);
          const month = new Date(2000, index, 1).toLocaleDateString('en-ZA', { month: 'short' });
          return <ActionButton key={key} style={styles.month} label={month} accessibilityLabel={`${month} ${year}${selected === key ? ', selected' : ''}`}
            variant={selected === key ? 'primary' : 'secondary'} onPress={() => setSelected(key)} />;
        })}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: spacing.sm },
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, marginTop: spacing.md },
  month: { flexBasis: '28%', flexGrow: 1 },
});
