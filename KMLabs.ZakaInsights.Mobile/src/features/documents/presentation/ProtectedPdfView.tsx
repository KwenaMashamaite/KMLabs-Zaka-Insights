import type { ReactNode } from 'react';
import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useRef, useState } from 'react';
import { Platform, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import { DocumentPasswordDialog } from '../../uploads/presentation/components/DocumentPasswordDialog';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import { readProtectedDocument } from '../services/documentAccess';
import { openNativePdf } from '../services/nativePdfActions';

type PdfState = { kind: 'ready'; data: ArrayBuffer } | { kind: 'missing' | 'password' | 'denied' };

export function ProtectedPdfView({ scope, title, subtitle, fileName, passwordClient, read, onBack, actions }: {
  scope: string; title: string; subtitle?: string; fileName?: string; passwordClient: IUploadsApiClient;
  read: (signal: AbortSignal) => Promise<ArrayBuffer | null>; onBack: () => void; actions?: ReactNode;
}) {
  const [password, setPassword] = useState(false);
  const [busy, setBusy] = useState<'preview' | 'share'>();
  const [error, setError] = useState<string>();
  const flight = useRef(false);
  usePreventRemove(!!busy, () => {});
  const load = useCallback(async (signal: AbortSignal): Promise<PdfState> => {
    try {
      const result = await readProtectedDocument(passwordClient, signal, () => read(signal));
      if (result.kind === 'password') return result;
      return result.data === null ? { kind: 'missing' } : { kind: 'ready', data: result.data };
    } catch (problem) {
      if (problem instanceof ApiHttpError) {
        if (problem.statusCode === 404) return { kind: 'missing' };
        if (problem.statusCode === 401 || problem.statusCode === 403) return { kind: 'denied' };
      }
      throw problem;
    }
  }, [passwordClient, read]);
  const state = useLoadBoundary('protected-pdf:' + scope, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const enabled = state.data?.kind === 'ready' && !state.failure && state.activity === 'idle' && !busy;

  async function open(action: 'preview' | 'share') {
    if (!enabled || flight.current || state.data?.kind !== 'ready') return;
    flight.current = true;
    setBusy(action);
    setError(undefined);
    try {
      const outcome = await openNativePdf(state.data.data, action, fileName);
      if (outcome !== 'opened') setError(action === 'preview' ? 'Couldn’t open a PDF viewer. Try Download / share to open or save the file.'
        : 'Couldn’t share this PDF. Check whether file sharing is available on this device.');
    } catch {
      setError('Couldn’t open the PDF on this device.');
    } finally {
      flight.current = false;
      setBusy(undefined);
    }
  }

  return <Screen backdrop="home" header={<ScreenHeader title={title} description="Preview or share the retained PDF." subtitle={subtitle} onBack={busy ? undefined : onBack} />}
    refreshControl={busy ? undefined : refreshControl}
    footer={<View style={{ gap: spacing.sm }}>
      {Platform.OS === 'android' ? <ActionButton label="Preview PDF" variant="secondary" busy={busy === 'preview'} disabled={!enabled}
        onPress={() => { void open('preview'); }} /> : null}
      <ActionButton label="Download / share" busy={busy === 'share'} disabled={!enabled} onPress={() => { void open('share'); }} />
    </View>}>
    <LoadBoundary state={state} loadingLabel="Loading the retained PDF" failureTitle="Couldn’t load the PDF" empty={state.data?.kind === 'missing'}
      emptyTitle="PDF unavailable" emptyMessage="This document no longer has an accessible retained PDF." onRetry={refresh}>
      {state.data?.kind === 'password' ? <FeedbackNotice title="Document password required" message="Set a document password before opening this PDF."
        actionLabel="Set document password" onAction={() => setPassword(true)} /> : null}
      {state.data?.kind === 'denied' ? <FeedbackNotice title="You don’t have access to this PDF" /> : null}
      {state.data?.kind === 'ready' ? <FeedbackNotice title="Original password-protected PDF"
        message="Use your document password if your PDF viewer asks for it." tone="info" variant="panel" /> : null}
      {state.data?.kind === 'ready' && !state.failure ? actions : null}
      {error ? <FeedbackNotice title="PDF action unavailable" message={error} /> : null}
    </LoadBoundary>
    {password ? <DocumentPasswordDialog client={passwordClient} required visible onCancel={() => setPassword(false)}
      onSaved={() => { setPassword(false); refresh(); }} /> : null}
  </Screen>;
}
