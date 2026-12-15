import { ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { AppColors } from '../../theme/appTheme';
import { radius, spacing, typography } from '../../theme/layoutTokens';

interface FieldFrameProps {
  children: ReactNode;
  label?: string;
  error?: string;
  focused?: boolean;
  disabled?: boolean;
}

export function FieldFrame({ children, label, error, focused = false, disabled = false }: FieldFrameProps) {
  const { colors } = useAppTheme();
  const styles = createStyles(colors);

  return (
    <View style={styles.group}>
      {label ? <Text style={styles.label}>{label}</Text> : null}
      <View style={[styles.shell, focused && styles.focused, !!error && styles.invalid, disabled && styles.disabled]}>
        {children}
      </View>
      {error ? <Text accessibilityLiveRegion="polite" style={styles.error}>{error}</Text> : null}
    </View>
  );
}

function createStyles(colors: AppColors) {
  return StyleSheet.create({
    group: { gap: spacing.xs },
    label: { ...typography.compactLabel, color: colors.muted },
    shell: {
      alignItems: 'center',
      backgroundColor: colors.surface,
      borderColor: colors.softBorder,
      borderRadius: radius.md,
      borderWidth: 1,
      flexDirection: 'row',
      gap: spacing.sm,
      minHeight: 50,
      paddingHorizontal: spacing.md,
    },
    focused: { borderColor: colors.border },
    invalid: { borderColor: colors.error },
    disabled: { opacity: 0.55 },
    error: { ...typography.caption, color: colors.error },
  });
}
