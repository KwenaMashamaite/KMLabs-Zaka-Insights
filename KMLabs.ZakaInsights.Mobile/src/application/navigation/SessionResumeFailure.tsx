import { useEffect, useRef, useState } from 'react';
import { FeedbackProvider, useErrorDialog } from 'kmlabs.components.reactnative';
import type { AppError } from '../../shared/errors/AppError';
import { errorPresentation } from '../../shared/feedback/errorPresentation';
import { shouldShowResumeFailure } from './resumeFailurePresentation';

/** Only an incident from the shared session operation can reach this app-wide host. */
export function SessionResumeFailure({ error, retrying, onRetry }: {
  error?: AppError;
  retrying: boolean;
  onRetry: () => void;
}) {
  const [dismissed, setDismissed] = useState<AppError>();
  if (!error || !shouldShowResumeFailure(error, dismissed, retrying)) return null;

  // Scope the shared dialog provider to the active incident. Reconnection or session expiry can
  // then remove this dialog without affecting other shared feedback or changing the root layout.
  return (
    <FeedbackProvider>
      <PresentResumeFailure error={error} onDismiss={() => setDismissed(error)} onRetry={onRetry} />
    </FeedbackProvider>
  );
}

function PresentResumeFailure({ error, onDismiss, onRetry }: {
  error: AppError;
  onDismiss: () => void;
  onRetry: () => void;
}) {
  const showDialog = useErrorDialog();
  const actions = useRef({ onDismiss, onRetry });
  actions.current = { onDismiss, onRetry };

  useEffect(() => {
    const copy = errorPresentation(error, 'Couldn’t refresh your session');
    const retry = () => {
      actions.current.onDismiss();
      actions.current.onRetry();
    };
    const dismiss = () => actions.current.onDismiss();
    showDialog({
      title: copy.heading,
      message: copy.message,
      kind: error.kind === 'unexpected' || error.kind === 'sessionRecoveredRetry' ? 'unknown' : error.kind,
      primary: error.isRetryable ? { label: 'Retry', onPress: retry } : { label: 'Continue', onPress: dismiss },
      secondary: error.isRetryable ? { label: 'Continue', onPress: dismiss } : undefined,
    });
  }, [error, showDialog]);

  return null;
}
