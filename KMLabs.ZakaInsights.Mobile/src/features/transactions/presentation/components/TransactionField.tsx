import { ReactNode } from 'react';
import { Text, TextInput, View } from 'react-native';
import { TransactionStyles } from '../transactionStyles';

interface TransactionFieldProps {
  styles: TransactionStyles;
  label: string;
  value: string;
  onChangeText?: (value: string) => void;
  placeholder?: string;
  children?: ReactNode;
  multiline?: boolean;
}

export function TransactionField({ styles, label, value, onChangeText, placeholder, children, multiline = false }: TransactionFieldProps) {
  return <View style={styles.fieldGroup}><Text style={styles.fieldLabel}>{label}</Text><View style={styles.fieldShell}>{onChangeText ? <TextInput multiline={multiline} onChangeText={onChangeText} placeholder={placeholder} placeholderTextColor="#777773" style={[styles.fieldInput, multiline && { minHeight: 80, textAlignVertical: 'top' }]} value={value} /> : <Text style={styles.fieldValue}>{value || placeholder}</Text>}{children}</View></View>;
}
