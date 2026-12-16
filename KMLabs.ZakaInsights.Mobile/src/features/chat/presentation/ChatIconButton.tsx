import { Pressable, StyleSheet } from 'react-native';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import type { ControlIconName } from '../../../shared/components/ControlIcon';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius } from '../../../theme/layoutTokens';

export function ChatIconButton({ label, icon, onPress, disabled = false, primary = false }: {
  label: string; icon: ControlIconName; onPress: () => void; disabled?: boolean; primary?: boolean;
}) {
  const { colors } = useAppTheme();

  return <Pressable accessibilityLabel={label} accessibilityRole="button" accessibilityState={{ disabled }}
    disabled={disabled} onPress={onPress} android_ripple={{ color: colors.border, borderless: false }}
    style={({ pressed }) => [styles.button, {
      borderColor: colors.softBorder, backgroundColor: primary && !disabled ? colors.action : colors.surfaceRaised,
      opacity: pressed ? 0.78 : 1,
    }]}>
    <ControlIcon name={icon} color={disabled ? colors.quiet : primary ? colors.actionText : colors.text} size={19} />
  </Pressable>;
}

const styles = StyleSheet.create({
  button: { width: 44, height: 44, alignItems: 'center', justifyContent: 'center', borderWidth: 1, borderRadius: radius.md, overflow: 'hidden' },
});
