import { Pressable, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { Budget } from '../../models/Budget';
import { formatMonth } from '../../viewmodels/budgetFormatting';
import { getBudgetKey } from '../../viewmodels/useBudgetsOverviewViewModel';
import { BudgetStyles } from '../budgetStyles';

interface BudgetPeriodSheetProps {
  budgets: Budget[];
  onAdd?: () => void;
  onClose: () => void;
  onSelect: (value: string) => void;
  selected: string;
  styles: BudgetStyles;
  visible: boolean;
}

export function BudgetPeriodSheet({ budgets, onAdd, onClose, onSelect, selected, styles, visible }: BudgetPeriodSheetProps) {
  return (
    <BottomSheet visible={visible} title="Choose budget month" eyebrow="Budget period" onClose={onClose}
      footer={onAdd ? <ActionButton label="Add budget period" onPress={onAdd} /> : <ActionButton label="Cancel" variant="secondary" onPress={onClose} />}>
      {budgets.map((budget) => {
        const key = getBudgetKey(budget);
        return (
          <Pressable key={key} accessibilityRole="radio" accessibilityState={{ checked: selected === key }}
            onPress={() => { onSelect(key); onClose(); }} style={[styles.option, selected === key && styles.optionActive]}>
            <View style={{ flex: 1, gap: 3 }}>
              <Text style={styles.optionText}>{formatMonth(budget.month)}</Text>
              <Text style={styles.optionMeta}>{budget.isFinalized ? 'Finalized budget' : budget.budgetItemCount + ' budget items'}</Text>
            </View>
            {selected === key ? <Text style={styles.optionCheck}>✓</Text> : null}
          </Pressable>
        );
      })}
      {onAdd ? <ActionButton label="Cancel" variant="text" onPress={onClose} /> : null}
    </BottomSheet>
  );
}