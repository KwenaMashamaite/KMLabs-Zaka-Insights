import { useSessionInteraction } from '../interaction/SessionActivity';
import { ReactNode, useCallback, useEffect, useMemo, useRef } from 'react';
import {
  Animated,
  Keyboard,
  KeyboardAvoidingView,
  Modal,
  PanResponder,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  View,
  useWindowDimensions,
  Easing,
} from 'react-native';
import { useReducedMotion } from '../motion/useReducedMotion';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';
import type { FeedbackTone } from '../../theme/appTheme';
import { feedbackPresentation } from '../feedback/feedbackPresentation';
import { ControlIcon } from './ControlIcon';
import { getSheetDismissal, sheetMotion, SheetDismissalSource, SheetDrag, shouldStartSheetDrag } from './sheetDismissal';

interface BottomSheetProps {
  visible: boolean;
  title: string;
  eyebrow?: string;
  subtitle?: string;
  purposeTone?: Extract<FeedbackTone, 'info' | 'warning'>;
  children?: ReactNode;
  footer?: ReactNode;
  dismissible?: boolean;
  onClose: () => void;
}

export function BottomSheet({
  visible, title, eyebrow, subtitle, purposeTone, children, footer, dismissible = true, onClose,
}: BottomSheetProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const purposeColors = purposeTone ? colors.feedback[purposeTone] : undefined;
  const insets = useSafeAreaInsets();
  const offset = useRef(new Animated.Value(0)).current;
  const { height } = useWindowDimensions();
  const reduced = useReducedMotion();
  const exit = useRef<Animated.CompositeAnimation | null>(null);
  const closing = useRef(false);
  const canDismiss = useRef(dismissible);
  const close = useRef(onClose);
  canDismiss.current = dismissible;
  close.current = onClose;

  const requestClose = useCallback((source: SheetDismissalSource, drag?: SheetDrag) => {
    const result = getSheetDismissal(source, dismissible, Keyboard.isVisible(), drag);
    if (result === 'hide-keyboard') {
      Keyboard.dismiss();
    } else if (result === 'close' && !closing.current) {
      closing.current = true;
      Keyboard.dismiss();
      if (source === 'drag' && !reduced) {
        exit.current = Animated.timing(offset, {
          toValue: height, duration: sheetMotion.exitDuration, easing: Easing.in(Easing.cubic), useNativeDriver: true,
        });
        exit.current.start(({ finished }) => {
          if (finished && canDismiss.current) {
            close.current();
          }
        });
      } else {
        close.current();
      }
    }
    return result;
  }, [dismissible, height, offset, reduced]);

  const drag = useMemo(() => {
    const reset = () => {
      if (reduced) {
        offset.setValue(0);
      } else {
        Animated.spring(offset, { toValue: 0, useNativeDriver: true, bounciness: 0 }).start();
      }
    };

    return PanResponder.create({
      onMoveShouldSetPanResponder: (_, gesture) => shouldStartSheetDrag(gesture.dx, gesture.dy, dismissible),
      onPanResponderGrant: () => offset.stopAnimation(),
      onPanResponderMove: (_, gesture) => offset.setValue(Math.max(0, gesture.dy)),
      onPanResponderRelease: (_, gesture) => {
        if (requestClose('drag', gesture) === 'close') {
          return;
        } else {
          reset();
        }
      },
      onPanResponderTerminate: reset,
    });
  }, [dismissible, offset, reduced, requestClose]);

  useEffect(() => {
    if (!visible || !dismissible) {
      exit.current?.stop();
      exit.current = null;
      closing.current = false;
      offset.setValue(0);
    }
    return () => {
      exit.current?.stop();
    };
  }, [dismissible, offset, visible]);

  return (
    <Modal
      animationType={reduced ? 'none' : 'fade'}
      navigationBarTranslucent
      onRequestClose={() => { recordInteraction(); requestClose('back'); }}
      statusBarTranslucent
      transparent
      visible={visible}
    >
      <KeyboardAvoidingView behavior={Platform.OS === 'ios' ? 'padding' : 'height'} style={styles.fill}
        onStartShouldSetResponderCapture={() => { recordInteraction(); return false; }}
        onTouchEnd={recordInteraction}>
        <Pressable
          accessibilityElementsHidden
          disabled={!dismissible}
          importantForAccessibility="no-hide-descendants"
          onPress={() => { requestClose('backdrop'); }}
          style={styles.backdrop}
        />
        <View pointerEvents="box-none" style={[styles.available, { paddingTop: insets.top + spacing.sm }]}>
          <Animated.View
            accessibilityViewIsModal
            style={[
              styles.sheet,
              {
                backgroundColor: colors.surface,
                borderColor: colors.softBorder,
                paddingBottom: Math.max(insets.bottom, spacing.md),
                transform: [{ translateY: offset }],
              },
            ]}
          >
            <View {...drag.panHandlers} style={styles.header}>
              <View style={[styles.handle, { backgroundColor: colors.border }]} />
              <View style={styles.headingRow}>
                {purposeColors && purposeTone ? (
                  <View style={[styles.purposeIcon, { backgroundColor: purposeColors.surface, borderColor: purposeColors.border }]}>
                    <ControlIcon name={feedbackPresentation[purposeTone].icon} color={purposeColors.foreground} />
                  </View>
                ) : null}
                <View style={styles.headingCopy}>
                  {eyebrow ? <Text style={[styles.eyebrow, { color: colors.muted }]}>{eyebrow}</Text> : null}
                  <Text accessibilityRole="header" style={[styles.title, { color: colors.text }]}>{title}</Text>
                  {subtitle ? <Text style={[styles.subtitle, { color: colors.muted }]}>{subtitle}</Text> : null}
                </View>
                <Pressable
                  accessibilityLabel="Close sheet"
                  accessibilityRole="button"
                  accessibilityState={{ disabled: !dismissible }}
                  disabled={!dismissible}
                  onPress={() => { requestClose('close'); }}
                  style={({ pressed }) => [
                    styles.close,
                    { backgroundColor: colors.surfaceRaised, opacity: pressed || !dismissible ? 0.55 : 1 },
                  ]}
                >
                  <ControlIcon name="close" color={colors.text} />
                </Pressable>
              </View>
            </View>
            {children ? (
              <ScrollView
                keyboardDismissMode={Platform.OS === 'ios' ? 'interactive' : 'on-drag'}
                keyboardShouldPersistTaps="handled"
                showsVerticalScrollIndicator={false}
                style={styles.body}
                contentContainerStyle={styles.bodyContent}
              >
                {children}
              </ScrollView>
            ) : null}
            {footer ? (
              <View style={[styles.footer, { borderTopColor: colors.softBorder }]}>{footer}</View>
            ) : null}
          </Animated.View>
        </View>
      </KeyboardAvoidingView>
    </Modal>
  );
}

const styles = StyleSheet.create({
  fill: { flex: 1 },
  backdrop: { position: 'absolute', top: 0, right: 0, bottom: 0, left: 0, backgroundColor: 'rgba(0, 0, 0, 0.56)' },
  available: { flex: 1, justifyContent: 'flex-end' },
  sheet: {
    borderTopLeftRadius: radius.xl,
    borderTopRightRadius: radius.xl,
    borderWidth: StyleSheet.hairlineWidth,
    maxHeight: '100%',
    overflow: 'hidden',
  },
  header: { paddingHorizontal: spacing.screen, paddingTop: spacing.sm, paddingBottom: spacing.md },
  handle: { alignSelf: 'center', borderRadius: radius.round, height: 4, marginBottom: spacing.md, width: 38 },
  headingRow: { alignItems: 'flex-start', flexDirection: 'row', gap: spacing.md },
  headingCopy: { flex: 1, minWidth: 0 },
  purposeIcon: { alignItems: 'center', borderRadius: radius.md, borderWidth: 1, height: 36, justifyContent: 'center', width: 36 },
  eyebrow: { ...typography.compactLabel, marginBottom: spacing.xs },
  title: typography.sheetTitle,
  subtitle: { ...typography.confirmation, marginTop: spacing.xs },
  close: { alignItems: 'center', borderRadius: radius.round, height: 44, justifyContent: 'center', width: 44 },
  body: { flexGrow: 0, flexShrink: 1 },
  bodyContent: { paddingHorizontal: spacing.screen, paddingBottom: spacing.md },
  footer: { borderTopWidth: StyleSheet.hairlineWidth, paddingHorizontal: spacing.screen, paddingTop: spacing.md },
});
