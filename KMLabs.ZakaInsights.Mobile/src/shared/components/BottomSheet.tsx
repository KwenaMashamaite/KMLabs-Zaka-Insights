import { type ReactNode } from 'react';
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
  dismissible?: boolean;
  onClose: () => void;
}

export function BottomSheet({
  visible, title, eyebrow, subtitle, purposeTone, children, footer, dismissible = true, onClose,
}: BottomSheetProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const purposeColors = purposeTone ? colors.feedback[purposeTone] : undefined;

  return (
    <SharedBottomSheet visible={visible} closeDisabled={!dismissible} title={title} subtitle={subtitle}
      eyebrow={eyebrow} footer={footer ? <View style={styles.footerContent}>{footer}</View> : undefined} onClose={onClose} onInteraction={recordInteraction}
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
