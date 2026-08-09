import { Modal, Pressable, Text, View } from 'react-native';
import { SalaryStyles } from '../salaryStyles';

interface SalaryChoiceSheetProps {
  labelFor: (value: string) => string;
  onClose: () => void;
  onSelect: (value: string) => void;
  options: string[];
  selected: string;
  styles: SalaryStyles;
  visible: boolean;
}

export function SalaryChoiceSheet({ labelFor, onClose, onSelect, options, selected, styles, visible }: SalaryChoiceSheetProps) {
  return (
    <Modal animationType="fade" onRequestClose={onClose} transparent visible={visible}>
      <Pressable style={styles.providerSheetBackdrop} onPress={onClose}>
        <Pressable style={styles.providerSheet} onPress={() => undefined}>
          <Text style={styles.providerSheetTitle}>Basis</Text>
          {options.map((option) => (
            <Pressable key={option} onPress={() => { onSelect(option); onClose(); }} style={[styles.providerOption, option === selected && styles.providerOptionActive]}>
              <Text style={styles.providerOptionText}>{labelFor(option)}</Text>
              {option === selected ? <Text style={styles.providerOptionCheck}>✓</Text> : null}
            </Pressable>
          ))}
        </Pressable>
      </Pressable>
    </Modal>
  );
}
