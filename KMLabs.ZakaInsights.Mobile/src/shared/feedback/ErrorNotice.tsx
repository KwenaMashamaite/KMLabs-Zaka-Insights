import { useState } from 'react';
import { FeedbackNotice } from './FeedbackNotice';
import { errorPresentation } from './errorPresentation';

export function ErrorNotice({ error, title, retained, busy = false, onRetry, compact, detail }: {
  error: unknown;
  title?: string;
  retained?: boolean;
  busy?: boolean;
  onRetry?: () => void;
  compact?: boolean;
  detail?: string;
}) {
  const [dismissed, setDismissed] = useState<{ error: unknown }>();
  const presentation = errorPresentation(error, title, retained, detail);
  if ((dismissed && dismissed.error === error) || presentation.error.kind === 'cancelled') return null;
  return <FeedbackNotice title={presentation.heading} message={presentation.message} icon={presentation.icon}
    busy={busy} compact={compact} tone={retained ? 'warning' : 'error'}
    actionLabel={onRetry && presentation.error.isRetryable ? (busy ? 'Trying again…' : 'Try again') : undefined}
    onAction={onRetry} onDismiss={() => setDismissed({ error })} />;
}
