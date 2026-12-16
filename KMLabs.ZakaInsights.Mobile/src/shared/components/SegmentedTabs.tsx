import { useState } from 'react';
import { Pressable, StyleProp, StyleSheet, Text, useWindowDimensions, View, ViewStyle } from 'react-native';
import { shouldStackSegmentedTabs } from './segmentedTabLayout';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';

interface SegmentedTabsProps<T extends string> {
  label: string;
  compact?: boolean;
  level?: 'primary' | 'nested';
  options: Array<{ value: T; label: string; disabled?: boolean }>;
  value: T;
  onChange: (value: T) => void;
  style?: StyleProp<ViewStyle>;
}

export function SegmentedTabs<T extends string>({ label, options, value, onChange, style, compact = false, level = 'primary' }: SegmentedTabsProps<T>) {
  const { colors } = useAppTheme();
  const { fontScale, width } = useWindowDimensions();
  const [measuredWidth, setMeasuredWidth] = useState<number | null>(null);
  const stacked = shouldStackSegmentedTabs(measuredWidth ?? width, fontScale, options.length, compact);
  const [focused, setFocused] = useState<T | null>(null);

  return (
    <View
      accessibilityLabel={label}
      accessibilityRole="tablist"
      onLayout={({ nativeEvent }) => setMeasuredWidth(nativeEvent.layout.width)}
      style={[styles.container, { backgroundColor: level === 'nested' ? colors.surfaceRaised : colors.surface, borderColor: colors.softBorder }, stacked && styles.stacked, style]}
    >
      {options.map((option) => {
        const selected = option.value === value;
        return (
          <Pressable
            accessibilityRole="tab"
            accessibilityLabel={option.label}
            accessibilityState={{ selected, disabled: !!option.disabled }}
            disabled={option.disabled}
            key={option.value}
            onBlur={() => setFocused(null)}
            onFocus={() => setFocused(option.value)}
            onPress={() => onChange(option.value)}
            style={({ pressed }) => [
              styles.tab,
              stacked && styles.stackedTab,
              selected && { backgroundColor: level === 'nested' ? colors.surface : colors.surfaceRaised, borderColor: colors.border },
              focused === option.value && { borderColor: colors.text, borderWidth: 2 },
              option.disabled && styles.disabled,
              pressed && styles.pressed,
            ]}
          >
            <Text style={[styles.label, (compact || level === 'nested') && { fontSize: typography.body.fontSize }, selected && styles.selectedLabel, { color: selected ? colors.text : colors.muted }]}>{option.label}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  container: { borderRadius: radius.md, borderWidth: 1, flexDirection: 'row', flexWrap: 'wrap', gap: spacing.xs, padding: spacing.xs },
  stacked: { flexDirection: 'column', flexWrap: 'nowrap' },
  tab: { alignItems: 'center', borderColor: 'transparent', borderRadius: radius.sm, borderWidth: 1, flexGrow: 1, flexShrink: 0, maxWidth: '100%', justifyContent: 'center', minHeight: 44, paddingHorizontal: spacing.xs, paddingVertical: spacing.xs },
  stackedTab: { alignSelf: 'stretch', flexGrow: 0 },
  label: { ...typography.segment, textAlign: 'center' },
  selectedLabel: typography.segmentSelected,
  disabled: { opacity: 0.5 },
  pressed: { opacity: 0.78 },
});
