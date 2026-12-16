import { ActivityIndicator, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../components/ActionButton';
import { ControlIcon } from '../components/ControlIcon';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';
import type { FeedbackTone } from '../../theme/appTheme';
import type { LoadFailure } from './LoadController';
import { feedbackPresentation } from './feedbackPresentation';

interface FeedbackNoticeProps {
  title: string;
  message?: string;
  tone?: FeedbackTone;
  busy?: boolean;
  variant?: 'panel' | 'inline';
  compact?: boolean;
  actionLabel?: string;
  onAction?: () => void;
}

export function FeedbackNotice({
  title, message, tone = 'error', variant = 'inline', busy = false, compact = false, actionLabel, onAction,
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
        {busy ? <ActivityIndicator color={foreground} size="small" /> : <ControlIcon name={icon} color={foreground} />}
      </View>
      <View style={styles.copyGroup}>
        <View accessibilityLiveRegion={liveRegion} accessibilityRole={role} style={styles.copyText}>
          <Text style={[styles.title, { color: foreground }]}>{title}</Text>
          {message ? <Text style={[styles.copy, { color: foreground }]}>{message}</Text> : null}
        </View>
        {actionLabel && onAction ? (
          <ActionButton label={actionLabel} onPress={onAction} style={styles.action} variant="secondary" />
        ) : null}
      </View>
    </View>
  );
}

export function loadFailureCopy(failure: LoadFailure, retained: boolean): string {
  if (failure.kind === 'connection') {
    return retained
      ? 'You may be offline. Showing the last loaded results. Check your connection and try again.'
      : 'Check your connection and try again.';
  }

  return retained
    ? 'Showing the last loaded results. Try refreshing again.'
    : 'Something went wrong. Please try again.';
}

const styles = StyleSheet.create({
  notice: { alignItems: 'flex-start', borderRadius: radius.lg, borderWidth: 1, borderStartWidth: 3,
    flexDirection: 'row', gap: spacing.sm, padding: spacing.md },
  panel: { padding: spacing.lg },
  compact: { padding: spacing.sm },
  icon: { alignItems: 'center', justifyContent: 'center', minHeight: 24, minWidth: 24 },
  compactIcon: { alignItems: 'center', justifyContent: 'center', minHeight: 20, minWidth: 20 },
  copyGroup: { flex: 1, minWidth: 0, gap: spacing.xs },
  copyText: { gap: spacing.xs },
  title: { ...typography.contentHeading },
  copy: typography.body,
  action: { alignSelf: 'flex-start', marginTop: spacing.sm },
});
