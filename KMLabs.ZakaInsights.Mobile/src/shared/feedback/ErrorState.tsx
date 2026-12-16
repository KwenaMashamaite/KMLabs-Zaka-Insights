import { FeedbackStatusPanel } from 'kmlabs.components.reactnative';
import { ActionButton } from '../components/ActionButton';
import { ControlIcon } from '../components/ControlIcon';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { errorPresentation } from './errorPresentation';

/** A failed initial load is never presented as an empty result. */
export function ErrorState({ error, title, busy = false, onRetry, detail }: {
  error: unknown;
  title?: string;
  busy?: boolean;
  onRetry?: () => void;
  detail?: string;
}) {
  const { colors } = useAppTheme();
  const feedback = colors.feedback.error;
  const presentation = errorPresentation(error, title, false, detail);
  if (presentation.error.kind === 'cancelled') return null;
  return <FeedbackStatusPanel appearance="flat" title={presentation.heading} message={presentation.message}
    tint={feedback} leading={<ControlIcon name={presentation.icon} size={28} color={feedback.foreground} />}
    action={onRetry && presentation.error.isRetryable ? <ActionButton label={busy ? 'Trying again…' : 'Try again'}
      icon="refresh" busy={busy} onPress={onRetry} /> : null} />;
}
