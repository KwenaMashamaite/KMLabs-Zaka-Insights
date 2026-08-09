import { Pressable, Text } from 'react-native';
import { TransactionStyles } from '../transactionStyles';

interface TransactionCheckBoxProps {
  styles: TransactionStyles;
  label: string;
  value: boolean;
  onChange: (value: boolean) => void;
}

export function TransactionCheckBox({ styles, label, value, onChange }: TransactionCheckBoxProps) {
  return <Pressable accessibilityRole="checkbox" accessibilityState={{ checked: value }} onPress={() => onChange(!value)} style={styles.checkboxRow}><Text style={[styles.checkbox, value && styles.checkboxChecked]}>{value ? <Text style={styles.checkboxText}>✓</Text> : null}</Text><Text style={styles.checkboxLabel}>{label}</Text></Pressable>;
}
