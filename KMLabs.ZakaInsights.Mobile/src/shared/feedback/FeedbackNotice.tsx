import { InlineFeedback } from 'kmlabs.components.reactnative';
import { ActivityIndicator, StyleSheet } from 'react-native';
import { ActionButton } from '../components/ActionButton';
import { ControlIcon, type ControlIconName } from '../components/ControlIcon';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing } from '../../theme/layoutTokens';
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

  return <InlineFeedback title={title} message={message} tint={{ foreground, surface, border }}
    presentation={compact ? 'compact' : variant === 'panel' ? 'panel' : 'accent'}
    accessibilityRole={role} accessibilityLiveRegion={liveRegion}
    leading={busy ? <ActivityIndicator color={foreground} size="small" /> : <ControlIcon name={customIcon ?? icon} color={foreground} />}
    action={actionLabel && onAction ? <ActionButton label={actionLabel} busy={busy} onPress={onAction}
      style={styles.action} variant="secondary" /> : null}
    onDismiss={onDismiss} dismissLabel={`Dismiss ${title}`} dismissIcon={<ControlIcon name="close" size={18} color={foreground} />} />;
}

export function loadFailureCopy(failure: LoadFailure, retained: boolean): string {
  return errorPresentation(failure, undefined, retained).message;
}

const styles = StyleSheet.create({ action: { alignSelf: 'flex-start', marginTop: spacing.sm } });
