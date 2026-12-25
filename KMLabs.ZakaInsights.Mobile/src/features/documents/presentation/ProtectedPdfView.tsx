import { SuccessFeedback } from '../../../shared/feedback/SuccessFeedback';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import type { ReactNode } from 'react';
import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useRef, useState } from 'react';
import { Platform, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import { DocumentPasswordDialog } from '../../uploads/presentation/components/DocumentPasswordDialog';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import { readProtectedDocument } from '../services/documentAccess';
import { downloadNativePdf, openNativePdf } from '../services/nativePdfActions';

interface PdfFile<T> { bytes: ArrayBuffer; preview?: T; fileName?: string }
type PdfState<T> = { kind: 'ready'; file: PdfFile<T> } | { kind: 'missing' | 'password' };
type PdfAction = 'preview' | 'share' | 'download';

interface ProtectedPdfViewProps<T> {
  scope: string;
  title: string;
  subtitle?: string;
  fileName?: string;
  passwordClient: IUploadsApiClient;
  read: (signal: AbortSignal) => Promise<ArrayBuffer | PdfFile<T> | null>;
  onBack: () => void;
  actions?: ReactNode;
  downloadOnly?: boolean;
  presentation?: { description: string; renderPreview: (preview: T) => ReactNode };
}

export function ProtectedPdfView<T>({ scope, title, subtitle, fileName, passwordClient, read, onBack, actions, presentation, downloadOnly = false }: ProtectedPdfViewProps<T>) {
  const [password, setPassword] = useState(false);
  const [busy, setBusy] = useState<PdfAction>();
  const [error, setError] = useState<string>();
  const [saved, setSaved] = useState(false);
  const flight = useRef(false);
  usePreventRemove(!!busy, () => {});
  const load = useCallback(async (signal: AbortSignal): Promise<PdfState<T>> => {
    const result = await readProtectedDocument(passwordClient, signal, () => read(signal));
    if (result.kind === 'password') return result;
    if (result.data === null) return { kind: 'missing' };
    return { kind: 'ready', file: result.data instanceof ArrayBuffer ? { bytes: result.data } : result.data };
  }, [passwordClient, read]);
  const state = useLoadBoundary('protected-pdf:' + scope, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const file = state.data?.kind === 'ready' && !state.failure ? state.data.file : undefined;
  const enabled = !!file && state.activity === 'idle' && !busy;

  async function open(action: PdfAction) {
    if (!enabled || flight.current || !file) return;
    flight.current = true;
    setBusy(action);
    setError(undefined);
    setSaved(false);
    const exportName = file.fileName ?? fileName;
    try {
      if (action === 'download') {
        const result = await downloadNativePdf(file.bytes, exportName, !downloadOnly);
        if (result === 'saved') setSaved(true);
        else if (result === 'unavailable' || result === 'failed') setError('Couldn’t save this PDF. Try choosing a different folder.');
        return;
      }
      const outcome = await openNativePdf(file.bytes, action, exportName);
      if (outcome !== 'opened') setError(action === 'preview' ? ((presentation || downloadOnly) ? 'Couldn’t open a PDF viewer. Try Download PDF to save the file.'
        : 'Couldn’t open a PDF viewer. Try Download / share to open or save the file.')
        : 'Couldn’t share this PDF. Check whether file sharing is available on this device.');
    } catch {
      setError('Couldn’t open the PDF on this device.');
    } finally {
      flight.current = false;
      setBusy(undefined);
    }
  }

  return <Screen backdrop="home" header={<ScreenHeader title={title} description={presentation?.description ?? (downloadOnly ? 'Preview or download the PDF.' : 'Preview or share the retained PDF.')}
    subtitle={subtitle} onBack={busy ? undefined : onBack} />}
    refreshControl={busy ? undefined : refreshControl}
    footer={presentation ? <ActionButton label="Download PDF" icon="download" busy={busy === 'download'} disabled={!enabled} onPress={() => { void open('download'); }} />
      : <View style={{ gap: spacing.sm }}>
        {Platform.OS === 'android' ? <ActionButton label="Preview PDF" variant="secondary" busy={busy === 'preview'} disabled={!enabled}
          onPress={() => { void open('preview'); }} /> : null}
        <ActionButton label={downloadOnly ? "Download PDF" : "Download / share"} icon="download" busy={busy === (downloadOnly ? 'download' : 'share')} disabled={!enabled} onPress={() => { void open(downloadOnly ? 'download' : 'share'); }} />
      </View>}>
    <LoadBoundary state={state} loadingLabel="Loading the retained PDF" failureTitle="Couldn’t load the PDF" empty={state.data?.kind === 'missing'}
      emptyTitle="PDF unavailable" emptyMessage="This document no longer has an accessible retained PDF." onRetry={refresh}>
      {state.data?.kind === 'password' ? <EmptyState icon="lock" title="Document password required" message="Set a document password before opening this PDF."
        actionLabel="Set document password" onAction={() => setPassword(true)} /> : null}
      {file ? (presentation && file.preview !== undefined ? <View style={{ gap: spacing.md }}>
        {presentation.renderPreview(file.preview)}
        {Platform.OS === 'android' ? <ActionButton label="Open original PDF" variant="secondary" busy={busy === 'preview'} disabled={!enabled}
          onPress={() => { void open('preview'); }} /> : null}
      </View> : <FeedbackNotice title="Original password-protected PDF"
        message="Use your document password if your PDF viewer asks for it." tone="info" variant="panel" />) : null}
      {file ? actions : null}
      {saved && file ? <SuccessFeedback title="PDF saved" message="The original PDF is in the folder you selected." onShown={() => setSaved(false)} /> : null}
      {error ? <FeedbackNotice title="PDF action unavailable" message={error} /> : null}
    </LoadBoundary>
    {password ? <DocumentPasswordDialog client={passwordClient} required visible onCancel={() => setPassword(false)}
      onSaved={() => { setPassword(false); refresh(); }} /> : null}
  </Screen>;
}
