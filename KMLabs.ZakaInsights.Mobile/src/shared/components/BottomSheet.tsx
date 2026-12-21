import { useState, type ReactElement, type ReactNode } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, View, type RefreshControlProps } from 'react-native';
import { BottomSheet as SharedBottomSheet, Icon, SheetFrame } from 'kmlabs.components.reactnative';
import { useAppTheme } from '../../theme/AppThemeProvider';
import type { FeedbackTone } from '../../theme/appTheme';
import { radius, spacing, typography } from '../../theme/layoutTokens';
import { feedbackPresentation } from '../feedback/feedbackPresentation';
import { useSessionInteraction } from '../interaction/SessionActivity';
import { SuccessFeedback } from '../feedback/SuccessFeedback';
import { SuccessToastScope, type SuccessToastMessage } from '../feedback/SuccessToastScope';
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
  refreshControl?: ReactElement<RefreshControlProps>;
  dismissible?: boolean;
  successToast?: SuccessToastMessage | null;
  onSuccessToastShown?: () => void;
  onClose: () => void;
}

export function BottomSheet({
  visible, title, eyebrow, subtitle, purposeTone, children, footer, pinned, refreshControl, dismissible = true, successToast, onSuccessToastShown, onClose,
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

  const footerContent = successToast === undefined ? footer : <SuccessToastScope render={(toast) => (
    <View style={styles.footerContent}>
      {footer}
      {toast}
      {successToast ? <SuccessFeedback title={successToast.title} message={successToast.detail} onShown={onSuccessToastShown} /> : null}
    </View>
  )} />;

  if (refreshControl) return (
    <SheetFrame key={frameKey} visible dismissDisabled={!dismissible} onDismiss={closeFrame} onInteraction={recordInteraction}
      dragContent={(dismiss) => (
        <View style={styles.scrollHeader}>
          <Text accessibilityRole="header" style={[typography.sheetTitle, styles.centered, { color: colors.text }]}>{title}</Text>
          {subtitle ? <Text style={[typography.body, styles.centered, { color: colors.muted }]}>{subtitle}</Text> : null}
          <Pressable accessibilityRole="button" accessibilityLabel="Close" accessibilityState={{ disabled: !dismissible }}
            disabled={!dismissible} onPress={dismiss} style={[styles.close, { borderColor: colors.border }]}>
            <Icon name="close" size={18} color={colors.text} />
          </Pressable>
        </View>
      )}>
      <ScrollView refreshControl={refreshControl} alwaysBounceVertical keyboardShouldPersistTaps="handled"
        style={[styles.scroll, { borderColor: colors.softBorder }]} contentContainerStyle={styles.scrollBody}>
        {pinned}
        {children}
      </ScrollView>
      {footerContent ? <View style={[styles.scrollFooter, { borderColor: colors.softBorder }]}>{footerContent}</View> : null}
    </SheetFrame>
  );

  return (
    <SharedBottomSheet key={frameKey} visible closeDisabled={!dismissible} title={title} subtitle={subtitle}
      eyebrow={eyebrow} pinned={pinned} footer={footerContent ? <View style={styles.footerContent}>{footerContent}</View> : undefined} onClose={closeFrame} onInteraction={recordInteraction}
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
  scrollHeader: { minHeight: 48, paddingHorizontal: 58, paddingBottom: spacing.md, gap: spacing.xs },
  centered: { textAlign: 'center' },
  close: { position: 'absolute', right: spacing.md, top: 0, width: 44, height: 44, alignItems: 'center', justifyContent: 'center', borderRadius: 22, borderWidth: StyleSheet.hairlineWidth },
  scroll: { flexGrow: 0, borderTopWidth: StyleSheet.hairlineWidth },
  scrollBody: { padding: spacing.md },
  scrollFooter: { paddingHorizontal: spacing.md, paddingTop: spacing.md, borderTopWidth: StyleSheet.hairlineWidth },
  footerContent: { flex: 1, minWidth: 0 },
  purposeIcon: { alignItems: 'center', borderRadius: radius.md, borderWidth: 1, height: 36, justifyContent: 'center', width: 36 },
});
