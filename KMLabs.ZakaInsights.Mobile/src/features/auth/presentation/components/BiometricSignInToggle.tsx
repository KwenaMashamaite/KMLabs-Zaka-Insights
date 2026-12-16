import { StyleSheet, Text, View } from 'react-native';
import { Toggle } from '../../../../shared/components/Toggle';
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
          {`Use your device’s ${label} instead of typing your password on future sign-ins. Sign in with your password once to set it up.`}
        </Text>
      </View>
      <Toggle
        accessibilityLabel={`Enable biometric sign-in with ${label}`}
        accessibilityHint="Applies after successful password sign-in."
        disabled={disabled}
        onValueChange={onToggle}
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
  title: { ...typography.contentHeading },
});
