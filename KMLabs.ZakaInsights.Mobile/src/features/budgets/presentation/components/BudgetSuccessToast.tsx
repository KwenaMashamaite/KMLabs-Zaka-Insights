import { useEffect, useRef } from 'react';
import { AccessibilityInfo, Animated, Platform, StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useReducedMotion } from '../../../../shared/motion/useReducedMotion';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';

export interface BudgetSuccessMessage {
  title: string;
  detail: string;
}

export function BudgetSuccessToast({ message }: { message: BudgetSuccessMessage }) {
  const { colors } = useAppTheme();
  const reducedMotion = useReducedMotion();
  const offset = useRef(new Animated.Value(0)).current;
  const label = `${message.title}. ${message.detail}`;
  const foreground = colors.feedback.success.foreground;

  useEffect(() => {
    offset.setValue(reducedMotion ? 0 : 16);
    if (reducedMotion) return;
    const animation = Animated.timing(offset, { toValue: 0, duration: 180, useNativeDriver: true });
    animation.start();
    return () => animation.stop();
  }, [message, offset, reducedMotion]);

  useEffect(() => {
    if (Platform.OS === 'ios') AccessibilityInfo.announceForAccessibility(label);
  }, [label, message]);

  return <Animated.View pointerEvents="none" accessible accessibilityLabel={label} accessibilityLiveRegion="polite"
    style={[styles.toast, { backgroundColor: colors.surfaceRaised, borderColor: colors.feedback.success.border, transform: [{ translateY: offset }] }]}>
    <ControlIcon name="check" size={18} color={foreground} />
    <View style={styles.content}>
      <Text style={[typography.compactLabel, { color: foreground }]}>{message.title}</Text>
      <Text numberOfLines={1} style={[typography.caption, { color: colors.text }]}>{message.detail}</Text>
    </View>
  </Animated.View>;
}

const styles = StyleSheet.create({
  toast: {
    position: 'absolute', start: spacing.screen, end: spacing.screen, bottom: spacing.md,
    minHeight: 48, borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md,
    paddingHorizontal: spacing.md, paddingVertical: spacing.sm, flexDirection: 'row',
    alignItems: 'center', gap: spacing.sm, zIndex: 1,
  },
  content: { flex: 1, minWidth: 0 },
});
