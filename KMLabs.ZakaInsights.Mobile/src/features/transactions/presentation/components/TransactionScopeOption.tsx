import { Pressable, Text, View } from 'react-native';
import { TransactionStyles } from '../transactionStyles';

interface TransactionScopeOptionProps {
  styles: TransactionStyles;
  title: string;
  helper: string;
  value: boolean;
  onChange: (value: boolean) => void;
}

export function TransactionScopeOption({ styles, title, helper, value, onChange }: TransactionScopeOptionProps) {
  return <Pressable accessibilityRole="checkbox" accessibilityState={{ checked: value }} onPress={() => onChange(!value)} style={styles.scopeOption}><Text style={[styles.checkbox, value && styles.checkboxChecked]}>{value ? <Text style={styles.checkboxText}>✓</Text> : null}</Text><View style={styles.scopeOptionCopy}><Text style={styles.scopeOptionTitle}>{title}</Text><Text style={styles.scopeOptionHelper}>{helper}</Text></View></Pressable>;
}
