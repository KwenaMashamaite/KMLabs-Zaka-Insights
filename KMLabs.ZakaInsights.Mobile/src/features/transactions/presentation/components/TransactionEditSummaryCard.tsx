import { Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { spacing } from '../../../../theme/layoutTokens';
import { TransactionStyles } from '../transactionStyles';

interface TransactionEditSummaryCardProps {
  fields: Array<{ label: string; value: string }>;
  styles: TransactionStyles;
  sharedPanel?: boolean;
}

export function TransactionEditSummaryCard({ fields, styles, sharedPanel = false }: TransactionEditSummaryCardProps) {
  const Card = sharedPanel ? Panel : View;

  return (
    <Card style={sharedPanel ? { marginTop: spacing.md } : styles.editSummaryCard}>
      {fields.map((field, index) => (
        <View key={field.label} style={[styles.summaryField, index === fields.length - 1 && styles.summaryFieldLast]}>
          <Text style={styles.summaryFieldLabel}>{field.label}</Text>
          <Text style={styles.summaryFieldValue}>{field.value || '—'}</Text>
        </View>
      ))}
    </Card>
  );
}
