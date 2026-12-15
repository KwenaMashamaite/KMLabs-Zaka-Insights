import { Pressable, Text } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { BudgetStyles } from '../budgetStyles';

interface BudgetChoiceSheetProps<T extends string | number> {
  labelFor: (value: T) => string;
  onClose: () => void;
  onSelect: (value: T) => void;
  options: T[];
  selected: T | null;
  title: string;
  styles: BudgetStyles;
  visible: boolean;
}

export function BudgetChoiceSheet<T extends string | number>({ labelFor, onClose, onSelect, options, selected, styles, title, visible }: BudgetChoiceSheetProps<T>) {
  return (
    <BottomSheet visible={visible} title={title} eyebrow="Budget item" onClose={onClose}
      footer={<ActionButton label="Cancel" variant="secondary" onPress={onClose} />}>
      {options.map((value) => (
        <Pressable key={String(value)} accessibilityRole="radio" accessibilityState={{ checked: selected === value }}
          onPress={() => { onSelect(value); onClose(); }} style={[styles.option, selected === value && styles.optionActive]}>
          <Text style={styles.optionText}>{labelFor(value)}</Text>
          {selected === value ? <Text style={styles.optionCheck}>✓</Text> : null}
        </Pressable>
      ))}
    </BottomSheet>
  );
}