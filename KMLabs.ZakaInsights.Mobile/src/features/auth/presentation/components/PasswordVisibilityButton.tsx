import { Pressable, StyleSheet } from 'react-native';
import Svg, { Path } from 'react-native-svg';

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
      <Svg height={21} width={21} viewBox="0 0 24 24">
        <Path
          d="M2 12s3.6-6 10-6 10 6 10 6-3.6 6-10 6S2 12 2 12Zm10-3a3 3 0 1 0 0 6 3 3 0 0 0 0-6Z"
          fill="none"
          stroke={color}
          strokeWidth={1.7}
          strokeLinejoin="round"
        />
        {visible ? <Path d="m4 4 16 16" stroke={color} strokeWidth={1.7} strokeLinecap="round" /> : null}
      </Svg>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  button: { alignItems: 'center', height: 44, justifyContent: 'center', width: 44 },
  pressed: { opacity: 0.7 },
});
