import { StyleSheet, useWindowDimensions, View } from 'react-native';
import { TextField } from '../../../../shared/components/TextField';
import { spacing } from '../../../../theme/layoutTokens';
import type { MeasureField } from '../../viewmodels/transactionFilterDraft';

interface TransactionAmountBoundsProps {
  label: string;
  minimum: MeasureField;
  maximum: MeasureField;
  values: Partial<Record<MeasureField, string>>;
  errors: Partial<Record<MeasureField, string>>;
  onChange: (field: MeasureField, value: string) => void;
}

export function TransactionAmountBounds({ label, minimum, maximum, values, errors, onChange }: TransactionAmountBoundsProps) {
  const { width, fontScale } = useWindowDimensions();
  const stacked = width < 360 || fontScale > 1.3;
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
  row: { flexDirection: 'row', gap: spacing.md },
  stacked: { flexDirection: 'column' },
  field: { flex: 1, minWidth: 0 },
});