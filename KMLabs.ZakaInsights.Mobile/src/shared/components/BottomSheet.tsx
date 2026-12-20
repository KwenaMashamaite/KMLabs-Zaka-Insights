import { useState, type ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import { BottomSheet as SharedBottomSheet } from 'kmlabs.components.reactnative';
import { useAppTheme } from '../../theme/AppThemeProvider';
import type { FeedbackTone } from '../../theme/appTheme';
import { radius } from '../../theme/layoutTokens';
import { feedbackPresentation } from '../feedback/feedbackPresentation';
import { useSessionInteraction } from '../interaction/SessionActivity';
import { ControlIcon } from './ControlIcon';

interface BottomSheetProps {
  visible: boolean;
  title: string;
  eyebrow?: string;
  subtitle?: string;
  purposeTone?: Extract<FeedbackTone, 'info' | 'warning'>;
  children?: ReactNode;
  footer?: ReactNode;
  pinned?: ReactNode;
  dismissible?: boolean;
  onClose: () => void;
}

export function BottomSheet({
  visible, title, eyebrow, subtitle, purposeTone, children, footer, pinned, dismissible = true, onClose,
}: BottomSheetProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const [frameKey, setFrameKey] = useState(0);
  const purposeColors = purposeTone ? colors.feedback[purposeTone] : undefined;

  if (!visible) return null;

  function closeFrame() {
    if (!dismissible) return;
    // A close can return to an earlier stage without unmounting the owning editor.
    // Give that stage a fresh native frame so its dismissal remains available.
    setFrameKey((key) => key + 1);
    onClose();
  }

  return (
    <SharedBottomSheet key={frameKey} visible closeDisabled={!dismissible} title={title} subtitle={subtitle}
      eyebrow={eyebrow} pinned={pinned} footer={footer ? <View style={styles.footerContent}>{footer}</View> : undefined} onClose={closeFrame} onInteraction={recordInteraction}
      leading={purposeColors && purposeTone ? (
        <View style={[styles.purposeIcon, { backgroundColor: purposeColors.surface, borderColor: purposeColors.border }]}>
          <ControlIcon name={feedbackPresentation[purposeTone].icon} color={purposeColors.foreground} />
        </View>
      ) : undefined}>
      {children}
    </SharedBottomSheet>
  );
}

const styles = StyleSheet.create({
  footerContent: { flex: 1, minWidth: 0 },
  purposeIcon: { alignItems: 'center', borderRadius: radius.md, borderWidth: 1, height: 36, justifyContent: 'center', width: 36 },
});
