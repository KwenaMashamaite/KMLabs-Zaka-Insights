import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../components/ActionButton';
import { ControlIcon } from '../components/ControlIcon';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';
import { LoadFailure } from './LoadController';

interface FeedbackNoticeProps {
  title: string;
  message?: string;
  tone?: 'error' | 'warning' | 'info' | 'success';
  variant?: 'panel' | 'inline';
  compact?: boolean;
  actionLabel?: string;
  onAction?: () => void;
}

export function FeedbackNotice({
  title, message, tone = 'error', variant = 'inline', compact = false, actionLabel, onAction,
}: FeedbackNoticeProps) {
  const { colors } = useAppTheme();
  const foreground = tone === 'error' ? colors.error : tone === 'success' ? colors.positive : colors.text;
  const background = variant === 'panel'
    ? colors.surface
    : tone === 'error' ? colors.errorSurface : tone === 'success' ? colors.noticeSurface : colors.surfaceRaised;
  const icon = tone === 'success' ? 'check' : tone === 'info' ? 'refresh' : 'alert';

  return (
    <View
      accessibilityLiveRegion="polite"
      style={[styles.notice, compact && styles.compact, { backgroundColor: background, borderColor: colors.softBorder }]}
    >
      <View style={[styles.icon, { backgroundColor: colors.surfaceRaised }, compact && styles.compactIcon]}>
        <ControlIcon name={icon} color={foreground} />
      </View>
      <View style={styles.copyGroup}>
        <Text style={[styles.title, { color: variant === 'panel' ? colors.text : foreground }]}>{title}</Text>
        {message ? <Text style={[styles.copy, { color: tone === 'error' && variant === 'inline' ? colors.error : colors.muted }]}>{message}</Text> : null}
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
  notice: { borderRadius: radius.lg, borderWidth: 1, gap: spacing.xs, padding: spacing.lg },
  compact: { alignItems: 'flex-start', flexDirection: 'row', gap: spacing.sm, padding: spacing.md },
  icon: { alignItems: 'center', borderRadius: radius.sm, height: 32, justifyContent: 'center', marginBottom: spacing.xs, width: 32 },
  compactIcon: { backgroundColor: 'transparent', height: 20, marginBottom: 0, width: 20 },
  copyGroup: { flexShrink: 1, gap: spacing.xs },
  title: { ...typography.body, fontWeight: '800' },
  copy: typography.caption,
  action: { alignSelf: 'flex-start', marginTop: spacing.sm },
});
