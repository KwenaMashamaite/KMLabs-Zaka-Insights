import { ActivityIndicator, Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../components/ActionButton';
import { ControlIcon, type ControlIconName } from '../components/ControlIcon';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';
import type { FeedbackTone } from '../../theme/appTheme';
import type { LoadFailure } from './LoadController';
import { errorPresentation } from './errorPresentation';
import { feedbackPresentation } from './feedbackPresentation';

interface FeedbackNoticeProps {
  title: string;
  icon?: ControlIconName;
  message?: string;
  tone?: FeedbackTone;
  busy?: boolean;
  variant?: 'panel' | 'inline';
  compact?: boolean;
  actionLabel?: string;
  onAction?: () => void;
  onDismiss?: () => void;
}

export function FeedbackNotice({
  title, message, tone = 'error', variant = 'inline', busy = false, compact = false, actionLabel, onAction, onDismiss, icon: customIcon,
}: FeedbackNoticeProps) {
  const { colors } = useAppTheme();
  const { foreground, surface, border } = colors.feedback[tone];
  const { icon, liveRegion, role } = feedbackPresentation[tone];

  return (
    <View style={[
      styles.notice,
      variant === 'panel' && styles.panel,
      compact && styles.compact,
      { backgroundColor: surface, borderColor: border, borderStartColor: foreground },
    ]}>
      <View accessible={false} accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
        style={compact ? styles.compactIcon : styles.icon}>
        {busy ? <ActivityIndicator color={foreground} size="small" /> : <ControlIcon name={customIcon ?? icon} color={foreground} />}
      </View>
      <View style={styles.copyGroup}>
        <View accessibilityLiveRegion={liveRegion} accessibilityRole={role} style={styles.copyText}>
          <Text style={[styles.title, { color: foreground }]}>{title}</Text>
          {message ? <Text style={[styles.copy, { color: foreground }]}>{message}</Text> : null}
        </View>
        {actionLabel && onAction ? (
          <ActionButton label={actionLabel} busy={busy} onPress={onAction} style={styles.action} variant="secondary" />
        ) : null}
      </View>
      {onDismiss ? (
        <Pressable accessibilityRole="button" accessibilityLabel={`Dismiss ${title}`} onPress={onDismiss} style={styles.dismiss}>
          <ControlIcon name="close" size={18} color={foreground} />
        </Pressable>
      ) : null}
    </View>
  );
}

export function loadFailureCopy(failure: LoadFailure, retained: boolean): string {
  return errorPresentation(failure, undefined, retained).message;
}

const styles = StyleSheet.create({
  notice: { alignItems: 'flex-start', borderRadius: radius.lg, borderWidth: 1, borderStartWidth: 3,
    flexDirection: 'row', gap: spacing.sm, padding: spacing.md },
  panel: { padding: spacing.lg },
  compact: { padding: spacing.sm },
  icon: { alignItems: 'center', justifyContent: 'center', minHeight: 24, minWidth: 24 },
  dismiss: { alignItems: 'center', justifyContent: 'center', minHeight: 44, minWidth: 44 },
  compactIcon: { alignItems: 'center', justifyContent: 'center', minHeight: 20, minWidth: 20 },
  copyGroup: { flex: 1, minWidth: 0, gap: spacing.xs },
  copyText: { gap: spacing.xs },
  title: { ...typography.contentHeading },
  copy: typography.body,
  action: { alignSelf: 'flex-start', marginTop: spacing.sm },
});
