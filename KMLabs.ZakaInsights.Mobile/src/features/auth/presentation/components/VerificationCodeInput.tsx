import { useState } from 'react';
import { StyleSheet, Text, TextInput, useWindowDimensions, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';

interface VerificationCodeInputProps {
  length: number;
  value: string;
  onChangeText: (value: string) => void;
  disabled: boolean;
  invalid: boolean;
  autoFocus?: boolean;
}

export function VerificationCodeInput({ length, value, onChangeText, disabled, invalid, autoFocus = true }: VerificationCodeInputProps) {
  const { colors } = useAppTheme();
  const [focused, setFocused] = useState(autoFocus);
  const { fontScale } = useWindowDimensions();
  const activeIndex = Math.min(value.length, length - 1);

  return (
    <View style={styles.group}>
      <Text style={[typography.compactLabel, { color: colors.muted }]}>Verification code</Text>
      <View style={styles.row}>
        <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants" pointerEvents="none" style={[styles.cells, fontScale >= 1.4 && styles.wrappedCells]}>
          {Array.from({ length }, (_, index) => (
            <View
              key={index}
              style={[
                styles.cell,
                fontScale >= 1.4 && styles.wrappedCell,
                { backgroundColor: colors.surface, borderColor: colors.softBorder },
                focused && index === activeIndex && { borderColor: colors.border, borderWidth: 2 },
                invalid && { borderColor: colors.error },
              ]}
            >
              <Text style={[styles.digit, { color: value[index] ? colors.text : colors.quiet }]}>
                {value[index] || '–'}
              </Text>
            </View>
          ))}
        </View>
        <TextInput
          accessibilityLabel={`${length}-digit verification code`}
          autoComplete="one-time-code"
          autoFocus={autoFocus}
          caretHidden
          editable={!disabled}
          keyboardType="number-pad"
          onBlur={() => setFocused(false)}
          onChangeText={onChangeText}
          onFocus={() => setFocused(true)}
          style={styles.input}
          textContentType="oneTimeCode"
          value={value}
        />
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  group: { gap: spacing.xs },
  row: { position: 'relative' },
  cells: { flexDirection: 'row', gap: spacing.xs },
  wrappedCells: { flexWrap: 'wrap' },
  wrappedCell: { flexBasis: '28%' },
  cell: { alignItems: 'center', borderRadius: radius.md, borderWidth: 1, flex: 1, justifyContent: 'center', minHeight: 52, minWidth: 0 },
  digit: typography.sectionTitle,
  input: { bottom: 0, left: 0, opacity: 0.01, position: 'absolute', right: 0, top: 0 },
});
