import { Pressable, StyleSheet } from 'react-native';
import { Icon } from 'kmlabs.components.reactnative';

interface PasswordVisibilityButtonProps {
  color: string;
  visible: boolean;
  onPress: () => void;
  subject?: string;
}

export function PasswordVisibilityButton({ color, visible, onPress, subject = 'password' }: PasswordVisibilityButtonProps) {
  return (
    <Pressable
      accessibilityLabel={`${visible ? 'Hide' : 'Show'} ${subject}`}
      accessibilityRole="button"
      onPress={onPress}
      style={({ pressed }) => [styles.button, pressed && styles.pressed]}
    >
      <Icon name={visible ? "eyeOff" : "eye"} color={color} size={21} strokeWidth={1.7} />
    </Pressable>
  );
}

const styles = StyleSheet.create({
  button: { alignItems: 'center', height: 44, justifyContent: 'center', width: 44 },
  pressed: { opacity: 0.7 },
});
