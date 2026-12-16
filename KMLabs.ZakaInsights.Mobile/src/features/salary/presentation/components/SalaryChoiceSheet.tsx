import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { Pressable, Text } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SalaryStyles } from '../salaryStyles';

interface SalaryChoiceSheetProps {
  title?: string;
  labelFor: (value: string) => string;
  onClose: () => void;
  onSelect: (value: string) => void;
  options: string[];
  selected: string;
  styles: SalaryStyles;
  visible: boolean;
}

export function SalaryChoiceSheet({ title = 'Basis', labelFor, onClose, onSelect, options, selected, styles, visible }: SalaryChoiceSheetProps) {
  return (
    <BottomSheet visible={visible} title={title} onClose={onClose}>
      {options.map((option) => (
        <Pressable key={option} accessibilityRole="radio" accessibilityState={{ checked: option === selected }}
          onPress={() => { onSelect(option); onClose(); }} style={[styles.providerOption, option === selected && styles.providerOptionActive]}>
          <Text style={styles.providerOptionText}>{labelFor(option)}</Text>
          <SelectionMark selected={option === selected} />
        </Pressable>
      ))}
    </BottomSheet>
  );
}
