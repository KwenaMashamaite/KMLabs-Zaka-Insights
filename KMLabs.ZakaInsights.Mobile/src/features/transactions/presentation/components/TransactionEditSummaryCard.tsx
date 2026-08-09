import { Text, View } from 'react-native';
import { TransactionStyles } from '../transactionStyles';

interface TransactionEditSummaryCardProps {
  fields: Array<{ label: string; value: string }>;
  styles: TransactionStyles;
}

export function TransactionEditSummaryCard({ fields, styles }: TransactionEditSummaryCardProps) {
  return <View style={styles.editSummaryCard}>{fields.map((field, index) => <View key={field.label} style={[styles.summaryField, index === fields.length - 1 && styles.summaryFieldLast]}><Text style={styles.summaryFieldLabel}>{field.label}</Text><Text style={styles.summaryFieldValue}>{field.value || '—'}</Text></View>)}</View>;
}
