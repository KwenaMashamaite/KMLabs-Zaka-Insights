import { SuccessFeedback } from '../../../shared/feedback/SuccessFeedback';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { errorMessageOf } from '../../../shared/errors/errors';
import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { LibraryDocument } from '../models/LibraryDocument';
import { BudgetReportEmailError } from '../services/BudgetReportEmailClient';
import type { BudgetReportEmailClient } from '../services/BudgetReportEmailClient';
import { selectedBudgetEmailPath } from '../viewmodels/budgetReportEmail';

export function useBudgetReportEmail(client: BudgetReportEmailClient, document?: LibraryDocument) {
  const [confirm, setConfirm] = useState(false);
  const [busy, setBusy] = useState(false);
  const [queued, setQueued] = useState(false);
  const [error, setError] = useState<string>();
  const flight = useRef<AbortController | undefined>(undefined);
  usePreventRemove(busy, () => {});
  useEffect(() => () => flight.current?.abort(), []);
  const load = useCallback((signal: AbortSignal) => document && !selectedBudgetEmailPath(document)
    ? Promise.resolve(false) : client.allowed(!document, signal), [client, document]);
  const capability = useLoadBoundary('budget-email:' + (document?.id ?? 'current'), load);

  async function send() {
    if (flight.current || capability.data !== true || capability.failure) return;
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

  return { capability, confirm, busy, queued, error, send, start: () => { setError(undefined); setConfirm(true); },
    close: () => { if (!flight.current) setConfirm(false); }, clearQueued: () => setQueued(false) };
}

type EmailModel = ReturnType<typeof useBudgetReportEmail>;

export function BudgetReportEmailConfirmation({ model, document }: { model: EmailModel; document?: LibraryDocument }) {
  const { colors } = useAppTheme();
  return <BottomSheet visible={model.confirm} title={document ? 'Email this report?' : 'Email budget progress?'}
    dismissible={!model.busy} onClose={model.close}
    footer={<ActionButton label="Email me the report" icon="mail" busy={model.busy} disabled={model.busy}
      onPress={() => { void model.send(); }} />}>
    <View style={{ gap: spacing.md, alignItems: 'center' }}>
      <AppArtwork name="mail" size={52} />
      <Text style={[typography.body, { color: colors.text, textAlign: 'center' }]}>
        {document ? 'We’ll send this budget report to your registered email address.' : 'We’ll send a progress report for your current budget to your registered email address.'}
      </Text>
      {!document ? <Text style={[typography.body, { color: colors.muted, textAlign: 'center' }]}>This won’t add a PDF to Documents.</Text> : null}
      {model.error ? <FeedbackNotice title="Couldn’t queue the report" message={model.error} /> : null}
    </View>
  </BottomSheet>;
}

export function BudgetReportEmailFeedback({ model }: { model: EmailModel }) {
  return <>
    {model.queued ? <SuccessFeedback title="Email queued" message="The report was accepted for delivery to your registered email address." onExpire={model.clearQueued} /> : null}
    {model.capability.failure ? <ErrorNotice title="Couldn’t verify report email availability" error={model.capability.failure}
      busy={model.capability.activity !== 'idle'} onRetry={() => { void model.capability.refresh(); }} /> : null}
  </>;
}

export function BudgetReportEmailAction({ client, document }: { client: BudgetReportEmailClient; document?: LibraryDocument }) {
  const model = useBudgetReportEmail(client, document);
  if (model.capability.data === false && !model.queued) return null;
  return <View style={{ gap: spacing.sm }}>
    <BudgetReportEmailFeedback model={model} />
    {model.capability.data === true && !model.capability.failure ? <ActionButton label={document ? 'Email this report' : 'Email current budget progress'}
      icon="mail" trailingIcon="chevron-right" variant="secondary" disabled={model.busy || model.queued || model.capability.activity !== 'idle'} onPress={model.start} /> : null}
    <BudgetReportEmailConfirmation model={model} document={document} />
  </View>;
}
