import { useSessionInteraction } from '../interaction/SessionActivity';
import { useState } from 'react';
import { ActivityIndicator, Pressable, StyleProp, StyleSheet, Text, ViewStyle } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { AppColors } from '../../theme/appTheme';
import { radius, spacing, typography } from '../../theme/layoutTokens';
import { ControlIcon, ControlIconName } from './ControlIcon';

interface ActionButtonProps {
  label: string;
  accessibilityLabel?: string;
  onPress: () => void;
  variant?: 'primary' | 'secondary' | 'text' | 'danger';
  icon?: ControlIconName;
  trailingIcon?: ControlIconName;
  disabled?: boolean;
  busy?: boolean;
  style?: StyleProp<ViewStyle>;
}

export function ActionButton({ label, accessibilityLabel, onPress, variant = 'primary', icon, trailingIcon, disabled = false, busy = false, style }: ActionButtonProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const styles = createStyles(colors);
  const [focused, setFocused] = useState(false);
  const unavailable = disabled || busy;
  const color = variant === 'primary' ? colors.actionText : variant === 'danger' ? colors.error : colors.text;

  return (
    <Pressable
      accessibilityLabel={accessibilityLabel ?? label}
      accessibilityRole="button"
      accessibilityState={{ disabled: unavailable, busy }}
      disabled={unavailable}
      onBlur={() => setFocused(false)}
      onFocus={() => setFocused(true)}
      onPress={() => { recordInteraction(); onPress(); }}
      style={({ pressed }) => [
        styles.button,
        styles[variant],
        focused && !unavailable && styles.focused,
        pressed && styles.pressed,
        unavailable && !busy && styles.disabled,
        style,
      ]}
    >
      {busy ? <ActivityIndicator animating color={color} /> : icon ? <ControlIcon name={icon} color={color} /> : null}
      <Text style={[styles.label, variant === 'text' && typography.interactiveText, { color }]}>{label}</Text>
      {trailingIcon ? <ControlIcon name={trailingIcon} color={color} size={16} /> : null}
    </Pressable>
  );
}

function createStyles(colors: AppColors) {
  return StyleSheet.create({
    button: {
      alignItems: 'center',
      borderRadius: radius.md,
      borderWidth: 1,
      flexDirection: 'row',
      gap: spacing.sm,
      justifyContent: 'center',
      minHeight: 48,
      paddingHorizontal: spacing.lg,
      paddingVertical: spacing.sm,
    },
    primary: { backgroundColor: colors.action, borderColor: colors.action },
    danger: { backgroundColor: colors.errorSurface, borderColor: colors.error },
    secondary: { backgroundColor: colors.surface, borderColor: colors.softBorder },
    text: { backgroundColor: 'transparent', borderColor: 'transparent' },
    focused: { borderColor: colors.border, borderWidth: 2 },
    pressed: { opacity: 0.78 },
    disabled: { opacity: 0.5 },
    label: { ...typography.button, flexShrink: 1, textAlign: 'center' },
  });
}
