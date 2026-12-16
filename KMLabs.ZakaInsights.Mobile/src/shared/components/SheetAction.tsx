import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';
import { ControlIcon, ControlIconName } from './ControlIcon';

interface SheetActionProps {
  icon: ControlIconName;
  label: string;
  hint?: string;
  value?: { label: string; color: string };
  onPress: () => void;
}

export function SheetAction({ icon, label, hint, value, onPress }: SheetActionProps) {
  const { colors } = useAppTheme();

  return (
    <Pressable
      accessibilityLabel={value ? `${label}, ${value.label}` : label}
      accessibilityHint={hint}
      accessibilityRole="button"
      onPress={onPress}
      style={({ pressed }) => [
        styles.row,
        { backgroundColor: pressed ? colors.surfaceRaised : colors.surface, borderColor: colors.softBorder },
      ]}
    >
      <View style={[styles.icon, { backgroundColor: colors.surfaceRaised }]}>
        <ControlIcon name={icon} color={colors.muted} />
      </View>
      <View style={styles.copy}>
        <Text style={[styles.label, { color: colors.text }]}>{label}</Text>
        {value ? <Text style={[styles.value, { color: value.color }]}>{value.label}</Text> : null}
        {hint ? <Text style={[styles.hint, { color: colors.muted }]}>{hint}</Text> : null}
      </View>
      <Text accessibilityElementsHidden importantForAccessibility="no" style={[styles.arrow, { color: colors.muted }]}>›</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: {
    alignItems: 'center', borderRadius: radius.md, borderWidth: 1, flexDirection: 'row',
    gap: spacing.md, marginBottom: spacing.xs, minHeight: 56,
    paddingHorizontal: spacing.md, paddingVertical: spacing.sm,
  },
  icon: { alignItems: 'center', borderRadius: radius.sm, height: 36, justifyContent: 'center', width: 36 },
  copy: { flex: 1 },
  label: { ...typography.bodyLarge, fontWeight: '800' },
  value: { ...typography.body, fontWeight: '800', fontVariant: ['tabular-nums'] },
  hint: typography.caption,
  arrow: { fontSize: 24 },
});
