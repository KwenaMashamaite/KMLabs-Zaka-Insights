import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { TextField } from '../../../../shared/components/TextField';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionCurrencyField } from './TransactionCurrencyField';
import type { MeasureField } from '../../viewmodels/transactionFilterDraft';

interface TransactionAmountBoundsProps {
  label: string;
  compact?: boolean;
  minimum: MeasureField;
  maximum: MeasureField;
  values: Partial<Record<MeasureField, string>>;
  errors: Partial<Record<MeasureField, string>>;
  onChange: (field: MeasureField, value: string) => void;
}

export function TransactionAmountBounds({ label, minimum, maximum, values, errors, onChange, compact = false }: TransactionAmountBoundsProps) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const stacked = width < 360 || fontScale > 1.3;
  if (compact) {
    const messages = [...new Set([errors[minimum], errors[maximum]].filter(Boolean))];
    return <View style={styles.compact}>
      <Text style={[typography.compactLabel, { color: colors.muted }]}>{label}</Text>
      <View style={[styles.row, styles.compactRow, stacked && styles.stacked]}>
        {([minimum, maximum] as const).map((field, index) => <View key={field} style={!stacked && styles.field}>
          <TransactionCurrencyField label={index === 0 ? 'Minimum' : 'Maximum'}
            accessibilityLabel={(index === 0 ? 'Minimum ' : 'Maximum ') + label.toLowerCase() + ' (optional)'}
            value={values[field] ?? ''} invalid={Boolean(errors[field])} onChange={(value) => onChange(field, value)} />
        </View>)}
      </View>
      {messages.map((message) => <Text key={message} accessibilityLiveRegion="polite"
        style={[typography.caption, { color: colors.error }]}>{message}</Text>)}
    </View>;
  }
  return (
    <View style={[styles.row, stacked && styles.stacked]}>
      <View style={!stacked && styles.field}>
        <TextField label={'Minimum ' + label.toLowerCase() + ' (optional)'} placeholder="None" keyboardType="decimal-pad"
          value={values[minimum] ?? ''} error={errors[minimum]} onChangeText={(value) => onChange(minimum, value)} />
      </View>
      <View style={!stacked && styles.field}>
        <TextField label={'Maximum ' + label.toLowerCase() + ' (optional)'} placeholder="None" keyboardType="decimal-pad"
          value={values[maximum] ?? ''} error={errors[maximum]} onChangeText={(value) => onChange(maximum, value)} />
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  compact: { gap: spacing.xs },
  compactRow: { gap: spacing.sm },
  row: { flexDirection: 'row', gap: spacing.md },
  stacked: { flexDirection: 'column' },
  field: { flex: 1, minWidth: 0 },
});