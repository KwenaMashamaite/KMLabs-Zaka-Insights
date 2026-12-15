import { useState } from 'react';
import { Pressable, StyleProp, StyleSheet, Text, useWindowDimensions, View, ViewStyle } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';

interface SegmentedTabsProps<T extends string> {
  label: string;
  options: Array<{ value: T; label: string; disabled?: boolean }>;
  value: T;
  onChange: (value: T) => void;
  style?: StyleProp<ViewStyle>;
}

export function SegmentedTabs<T extends string>({ label, options, value, onChange, style }: SegmentedTabsProps<T>) {
  const { colors } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const stacked = fontScale >= 1.6;
  const [focused, setFocused] = useState<T | null>(null);

  return (
    <View
      accessibilityLabel={label}
      accessibilityRole="tablist"
      style={[styles.container, { backgroundColor: colors.surface, borderColor: colors.softBorder }, stacked && styles.stacked, style]}
    >
      {options.map((option) => {
        const selected = option.value === value;
        return (
          <Pressable
            accessibilityRole="tab"
            accessibilityState={{ selected, disabled: !!option.disabled }}
            disabled={option.disabled}
            key={option.value}
            onBlur={() => setFocused(null)}
            onFocus={() => setFocused(option.value)}
            onPress={() => onChange(option.value)}
            style={({ pressed }) => [
              styles.tab,
              selected && { backgroundColor: colors.surfaceRaised, borderColor: colors.border },
              focused === option.value && { borderColor: colors.text, borderWidth: 2 },
              option.disabled && styles.disabled,
              pressed && styles.pressed,
            ]}
          >
            <Text style={[styles.label, { color: selected ? colors.text : colors.muted }]}>{option.label}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  container: { borderRadius: radius.md, borderWidth: 1, flexDirection: 'row', gap: spacing.xs, padding: spacing.xs },
  stacked: { flexDirection: 'column' },
  tab: { alignItems: 'center', borderColor: 'transparent', borderRadius: radius.sm, borderWidth: 1, flex: 1, justifyContent: 'center', minHeight: 44, paddingHorizontal: spacing.xs, paddingVertical: spacing.xs },
  label: { ...typography.label, textAlign: 'center' },
  disabled: { opacity: 0.5 },
  pressed: { opacity: 0.78 },
});
