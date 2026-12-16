import { Pressable, StyleSheet, Text, type StyleProp, type ViewStyle } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { typography } from '../../theme/layoutTokens';

interface TextLinkProps {
  label: string;
  onPress: () => void;
  disabled?: boolean;
  style?: StyleProp<ViewStyle>;
}

export function TextLink({ label, onPress, disabled = false, style }: TextLinkProps) {
  const { colors } = useAppTheme();
  return (
    <Pressable accessibilityRole="link" accessibilityState={{ disabled }} disabled={disabled} onPress={onPress}
      style={({ pressed }) => [styles.hit, pressed && styles.pressed, style]}>
      <Text style={[typography.body, typography.interactiveText, styles.text, { color: disabled ? colors.muted : colors.text }]}>
        {label}
      </Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  hit: { justifyContent: 'center', minHeight: 44, maxWidth: '100%' },
  pressed: { opacity: 0.7 },
  text: { fontWeight: '800' },
});
