import { Pressable, Text } from 'react-native';
import { ThemeMode } from '../../../../theme/ThemeMode';
import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';

interface ThemeToggleProps {
  colors: AppColors;
  styles: AuthStyles;
  themeMode: ThemeMode;
  onPress: () => void;
}

export function ThemeToggle({ colors, styles, themeMode, onPress }: ThemeToggleProps) {
  const isDark = themeMode === 'dark';

  return (
    <Pressable
      accessibilityLabel={`Switch to ${isDark ? 'light' : 'dark'} theme`}
      accessibilityRole="button"
      onPress={onPress}
      style={({ pressed }) => [styles.headerButton, pressed && styles.buttonPressed]}
    >
      <Text style={{ color: colors.text, fontSize: 16 }}>{isDark ? '☼' : '☾'}</Text>
    </Pressable>
  );
}
