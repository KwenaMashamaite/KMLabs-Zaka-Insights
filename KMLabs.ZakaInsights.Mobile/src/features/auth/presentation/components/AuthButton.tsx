import { Pressable, Text } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';

interface AuthButtonProps {
  colors: AppColors;
  styles: AuthStyles;
  label: string;
  onPress: () => void;
  variant?: 'primary' | 'secondary';
  disabled?: boolean;
}

export function AuthButton({ colors, styles, label, onPress, variant = 'primary', disabled = false }: AuthButtonProps) {
  const isPrimary = variant === 'primary';

  return (
    <Pressable
      accessibilityRole="button"
      disabled={disabled}
      onPress={onPress}
      style={({ pressed }) => [
        styles.button,
        isPrimary ? styles.primaryButton : styles.secondaryButton,
        pressed && styles.buttonPressed,
        disabled && styles.buttonDisabled,
      ]}
    >
      <Text style={isPrimary ? styles.primaryButtonText : styles.secondaryButtonText}>{label}</Text>
    </Pressable>
  );
}
