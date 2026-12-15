import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { typography } from '../../theme/layoutTokens';
import { ControlIcon } from './ControlIcon';
import { FieldFrame } from './FieldFrame';

interface SelectFieldProps {
  label: string;
  value: string;
  onPress: () => void;
  disabled?: boolean;
  expanded?: boolean;
  error?: string;
}

export function SelectField({ label, value, onPress, disabled = false, expanded = false, error }: SelectFieldProps) {
  const { colors } = useAppTheme();
  const [focused, setFocused] = useState(false);

  return (
    <Pressable
      accessibilityLabel={`${label}, ${value}`}
      accessibilityRole="button"
      accessibilityState={{ disabled, expanded }}
      disabled={disabled}
      onBlur={() => setFocused(false)}
      onFocus={() => setFocused(true)}
      onPress={onPress}
    >
      <FieldFrame disabled={disabled} error={error} focused={focused} label={label}>
        <View style={styles.valueRow}>
          <Text style={[styles.value, { color: colors.text }]}>{value}</Text>
          <ControlIcon name="chevron-down" color={colors.muted} />
        </View>
      </FieldFrame>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  valueRow: { alignItems: 'center', flex: 1, flexDirection: 'row', gap: 8, paddingVertical: 10 },
  value: { ...typography.input, flex: 1, flexShrink: 1 },
});
