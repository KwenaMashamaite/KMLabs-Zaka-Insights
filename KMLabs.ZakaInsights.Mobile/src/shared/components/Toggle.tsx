import { useEffect, useRef } from 'react';
import { Animated, I18nManager, Pressable, StyleSheet, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius } from '../../theme/layoutTokens';
import { useReducedMotion } from '../motion/useReducedMotion';

const trackWidth = 44;
const trackHeight = 24;
const thumbSize = 18;
const thumbInset = 3;
const thumbTravel = trackWidth - thumbSize - 2 * thumbInset;

interface ToggleProps {
  accessibilityLabel: string;
  accessibilityHint?: string;
  disabled?: boolean;
  onValueChange: (value: boolean) => void;
  value: boolean;
}

export function Toggle({ accessibilityLabel, accessibilityHint, disabled = false, onValueChange, value }: ToggleProps) {
  const { colors } = useAppTheme();
  const reducedMotion = useReducedMotion();
  const position = useRef(new Animated.Value(value ? 1 : 0)).current;

  useEffect(() => {
    const nextPosition = value ? 1 : 0;
    if (reducedMotion) {
      position.setValue(nextPosition);
      return;
    }

    const transition = Animated.timing(position, { duration: 160, toValue: nextPosition, useNativeDriver: true });
    transition.start();
    return () => transition.stop();
  }, [position, reducedMotion, value]);

  return (
    <Pressable
      accessibilityLabel={accessibilityLabel}
      accessibilityHint={accessibilityHint}
      accessibilityRole="switch"
      accessibilityState={{ checked: value, disabled }}
      disabled={disabled}
      onPress={() => onValueChange(!value)}
      style={({ pressed }) => [styles.touchTarget, disabled ? styles.disabled : pressed && styles.pressed]}
    >
      <View
        style={[
          styles.track,
          { backgroundColor: value ? colors.action : colors.surfaceRaised, borderColor: value ? colors.action : colors.border },
        ]}
      >
        <Animated.View
          style={[
            styles.thumb,
            {
              backgroundColor: value ? colors.actionText : colors.text,
              transform: [{
                translateX: position.interpolate({ inputRange: [0, 1], outputRange: [0, I18nManager.isRTL ? -thumbTravel : thumbTravel] }),
              }],
            },
          ]}
        />
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  touchTarget: { alignItems: 'center', justifyContent: 'center', minHeight: 48, minWidth: 48 },
  track: { borderRadius: radius.round, borderWidth: 1, height: trackHeight, justifyContent: 'center', width: trackWidth },
  thumb: { borderRadius: radius.round, height: thumbSize, position: 'absolute', start: thumbInset - 1, width: thumbSize },
  disabled: { opacity: 0.5 },
  pressed: { opacity: 0.8 },
});
