import { useState } from 'react';
import { StyleSheet, Text, TextInput, useWindowDimensions, View } from 'react-native';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';

interface TransactionCurrencyFieldProps {
  label: 'Minimum' | 'Maximum';
  accessibilityLabel: string;
  value: string;
  invalid?: boolean;
  onChange: (value: string) => void;
}

/** Rand-denominated filter input with a persistent currency prefix and floating bound label. */
export function TransactionCurrencyField({ label, accessibilityLabel, value, invalid = false, onChange }: TransactionCurrencyFieldProps) {
  const { colors } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const interact = useSessionInteraction();
  const [focused, setFocused] = useState(false);
  const floated = focused || Boolean(value);
  const floatInset = Math.ceil(typography.caption.fontSize * Math.max(1, fontScale) / 2);
  const borderColor = invalid ? colors.error : focused || value ? colors.feedback.info.border : colors.softBorder;
  return <View style={{ paddingTop: floatInset }}>
    <View style={[styles.frame, { borderColor, backgroundColor: colors.solidSurface }]}>
      <Text accessible={false} style={[typography.body, { color: colors.muted }]}>R</Text>
      <TextInput accessibilityLabel={accessibilityLabel} keyboardType="decimal-pad" value={value}
        placeholder={floated ? undefined : label} placeholderTextColor={colors.muted}
        onFocus={() => { interact(); setFocused(true); }} onBlur={() => setFocused(false)}
        onChangeText={(next) => { interact(); onChange(next); }}
        style={[styles.input, { color: colors.text }]} />
      {floated ? <Text accessible={false} pointerEvents="none" style={[typography.caption, styles.floatingLabel,
        { top: -floatInset, backgroundColor: colors.solidSurface, color: invalid ? colors.error : colors.muted }]}>{label}</Text> : null}
    </View>
  </View>;
}

const styles = StyleSheet.create({
  frame: { flexDirection: 'row', alignItems: 'center', minHeight: 46, paddingHorizontal: spacing.md, gap: spacing.sm,
    borderWidth: 1, borderRadius: radius.md },
  input: { ...typography.input, flex: 1, minWidth: 0, paddingVertical: spacing.sm },
  floatingLabel: { position: 'absolute', left: spacing.md, paddingHorizontal: spacing.xs },
});
