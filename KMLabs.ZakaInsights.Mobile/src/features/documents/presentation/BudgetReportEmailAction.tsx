import { SuccessFeedback } from '../../../shared/feedback/SuccessFeedback';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { errorMessageOf } from '../../../shared/errors/errors';
import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useEffect, useRef, useState } from 'react';
import { View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { spacing } from '../../../theme/layoutTokens';
import type { LibraryDocument } from '../models/LibraryDocument';
import { BudgetReportEmailError } from '../services/BudgetReportEmailClient';
import type { BudgetReportEmailClient } from '../services/BudgetReportEmailClient';

export function BudgetReportEmailAction({ client, document }: { client: BudgetReportEmailClient; document?: LibraryDocument }) {
  const [confirm, setConfirm] = useState(false);
  const [busy, setBusy] = useState(false);
  const [queued, setQueued] = useState(false);
  const [error, setError] = useState<string>();
  const flight = useRef<AbortController | undefined>(undefined);
  usePreventRemove(busy, () => {});
  useEffect(() => () => flight.current?.abort(), []);
  const load = useCallback((signal: AbortSignal) => client.allowed(!document, signal), [client, document]);
  const capability = useLoadBoundary('budget-email:' + (document?.id ?? 'current'), load);

  async function send() {
    if (flight.current || capability.data !== true) return;
    const controller = new AbortController();
    flight.current = controller;
    setBusy(true);
    setError(undefined);
    try {
      await client.queue(document, controller.signal);
      if (!controller.signal.aborted) { setQueued(true); setConfirm(false); }
    } catch (failure) {
      if (!controller.signal.aborted) setError(failure instanceof BudgetReportEmailError ? failure.message
        : errorMessageOf(failure, 'Couldn’t confirm the email was queued. Check your inbox before trying again.'));
    } finally {
      flight.current = undefined;
      if (!controller.signal.aborted) setBusy(false);
    }
  }

  if (capability.data === false && !queued) return null;
  return <View style={{ gap: spacing.sm }}>
    {queued ? <SuccessFeedback title="Email queued" message="The report was accepted for delivery to your registered email address." onExpire={() => setQueued(false)} /> : null}
    {capability.failure ? <ErrorNotice title="Couldn’t verify report email availability" error={capability.failure}
      busy={capability.activity !== 'idle'} onRetry={() => { void capability.refresh(); }} /> : null}
    {capability.data === true && !capability.failure ? <ActionButton label={document ? 'Email budget report' : 'Email current budget progress'}
      variant="secondary" disabled={busy || queued || capability.activity !== 'idle'}
      onPress={() => { setError(undefined); setConfirm(true); }} /> : null}
    <ConfirmationSheet visible={confirm} title={document ? 'Email budget report?' : 'Email report so far?'}
      subtitle={document?.name ?? 'Current budget progress'} confirmLabel="Queue email" busy={busy}
      onCancel={() => { if (!flight.current) setConfirm(false); }} onConfirm={() => { void send(); }}>
      <FeedbackNotice title="Send to your registered email address"
        message={document ? 'This requests delivery of the selected budget report.' : 'This queues a progress report without adding a document to your library.'} tone="info" />
      {error ? <FeedbackNotice title="Couldn’t queue the report" message={error} /> : null}
    </ConfirmationSheet>
  </View>;
}
