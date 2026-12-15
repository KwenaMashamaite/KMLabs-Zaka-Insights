import { StyleSheet, Switch, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';

interface BiometricSignInToggleProps {
  label: string;
  selected: boolean;
  disabled: boolean;
  onToggle: (selected: boolean) => void;
}

export function BiometricSignInToggle({ label, selected, disabled, onToggle }: BiometricSignInToggleProps) {
  const { colors } = useAppTheme();

  return (
    <View style={[styles.panel, { backgroundColor: colors.surface, borderColor: colors.softBorder }]}>
      <View style={styles.copy}>
        <Text style={[styles.title, { color: colors.text }]}>Enable biometric sign-in</Text>
        <Text style={[typography.caption, { color: colors.muted }]}>
          Use your password to enable it for the next launch.
        </Text>
      </View>
      <Switch
        accessibilityLabel={`Enable biometric sign-in with ${label}`}
        accessibilityHint="Applies after successful password sign-in."
        accessibilityRole="switch"
        disabled={disabled}
        onValueChange={onToggle}
        thumbColor={selected ? colors.positive : colors.surfaceRaised}
        trackColor={{ false: colors.offset, true: colors.noticeSurface }}
        value={selected}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  panel: {
    alignItems: 'center',
    borderRadius: radius.md,
    borderWidth: 1,
    flexDirection: 'row',
    gap: spacing.md,
    minHeight: 62,
    paddingHorizontal: spacing.md,
    paddingVertical: spacing.sm,
  },
  copy: { flex: 1, gap: spacing.xs },
  title: { ...typography.label, fontSize: 14 },
});