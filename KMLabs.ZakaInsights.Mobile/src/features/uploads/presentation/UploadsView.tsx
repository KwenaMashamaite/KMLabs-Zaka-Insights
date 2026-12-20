import { SheetActionFooter } from '../../../shared/components/SheetActionFooter';
import { useFocusEffect, usePreventRemove } from '@react-navigation/native';
import { useCallback, useMemo, useState } from 'react';
import { BackHandler, StyleSheet, Text, View } from 'react-native';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { UploadProviderField } from './components/UploadProviderField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../shared/feedback/LoadingSkeleton';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { documentStorageNotice, loadDocumentStorageFeatures } from '../../documents/services/documentStorageNotice';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { UploadOutcome } from '../models/UploadOutcome';
import { AuthSession } from '../../auth/models/AuthSession';
import { maxUploadFiles } from '../models/uploadQueue';
import { uploadTypeDetails } from '../models/uploadOptions';
import { UploadFile, UploadMode } from '../models/UploadApiTypes';
import { UploadsApiClient } from '../services/UploadsApiClient';
import { DocumentPasswordDialog } from './components/DocumentPasswordDialog';
import { UploadDropZone } from './components/UploadDropZone';
import { UploadFileList } from './components/UploadFileList';
import { UploadProgress } from './components/UploadProgress';
import { UploadProviderSheet } from './components/UploadProviderSheet';
import { UploadResults } from './components/UploadResults';
import { UploadTabs } from './components/UploadTabs';
import { useUploadsViewModel } from '../viewmodels/useUploadsViewModel';

type QueueChange = { kind: 'mode'; mode: UploadMode } | { kind: 'provider'; provider: string }
  | { kind: 'clear' } | { kind: 'remove'; file: UploadFile };

interface UploadsViewProps {
  session: AuthSession;
}

export function UploadsView({ session }: UploadsViewProps) {
  const { colors } = useAppTheme();
  const http = useMemo(() => createAuthenticatedApiHttpClient(session.accessToken), [session.accessToken]);
  const client = useMemo(() => new UploadsApiClient(http), [http]);
  const viewModel = useUploadsViewModel(client);
  const [providerSheetVisible, setProviderSheetVisible] = useState(false);
  const [resultsVisible, setResultsVisible] = useState(false);
  const [resultDetail, setResultDetail] = useState<UploadOutcome | null>(null);
  const [showPassword, setShowPassword] = useState(false);
  const [queueChange, setQueueChange] = useState<QueueChange | null>(null);
  const loadStorage = useCallback((signal: AbortSignal) => loadDocumentStorageFeatures(http, signal), [http]);
  const storage = useLoadBoundary('uploads-document-storage', loadStorage);
  const notice = documentStorageNotice(viewModel.mode, storage.data, Boolean(storage.failure));
  const refresh = useLoadRefreshControl(storage.activity === 'refresh' ? 'refresh' : viewModel.passwordStatus.activity, () => {
    void viewModel.refreshPasswordStatus();
    void storage.refresh();
  });
  const selectedProvider = viewModel.providers.find((provider) => provider.id === viewModel.providerId) ?? viewModel.providers[0];
  const hasResults = viewModel.fileResults.length > 0;
  const showWorkspace = viewModel.passwordStatus.data?.isSet === true;
  const busy = viewModel.isUploading || viewModel.isPicking;
  const count = viewModel.files.length;
  const buttonText = `Import ${count} ${count === 1 ? 'file' : 'files'}`;
  const changeDestination = (next: Extract<QueueChange, { kind: 'mode' | 'provider' }>) => {
    if (busy || (next.kind === 'mode' ? next.mode === viewModel.mode : next.provider === viewModel.providerId)) return;
    if (count > 0) setQueueChange(next);
    else if (next.kind === 'mode') viewModel.setMode(next.mode);
    else viewModel.setProvider(next.provider);
  };
  const changingDestination = queueChange?.kind === 'provider' || queueChange?.kind === 'mode';
  function confirmQueueChange() {
    if (busy || !queueChange) return;
    if (queueChange.kind === 'mode') viewModel.setMode(queueChange.mode);
    if (queueChange.kind === 'provider') viewModel.setProvider(queueChange.provider);
    if (queueChange.kind === 'clear') viewModel.clearFiles();
    if (queueChange.kind === 'remove') viewModel.removeFile(queueChange.file.uri);
    setQueueChange(null);
  }

  usePreventRemove(viewModel.isUploading, () => {});
  useFocusEffect(useCallback(() => {
    if (!resultsVisible) return;
    const back = BackHandler.addEventListener('hardwareBackPress', () => {
      if (resultDetail) setResultDetail(null);
      else setResultsVisible(false);
      return true;
    });
    return () => back.remove();
  }, [resultDetail, resultsVisible]));

  if (resultsVisible && resultDetail) {
    const row = resultDetail;
    const title = row.state === 'imported' ? 'File imported' : row.state === 'uncertain' ? 'Import not confirmed'
      : row.state === 'not-started' ? 'File not sent' : 'File not imported';
    return <Screen header={<ScreenHeader title={title} description={row.state === 'imported' ? 'Review what was imported from this file.' : row.state === 'uncertain' ? 'Review why the app could not confirm this import.' : 'See why this file was not imported.'} eyebrow="Uploads" subtitle={row.fileName} onBack={() => setResultDetail(null)} />}>
      <FeedbackNotice title={title} message={row.message} tone={row.state === 'imported' ? 'success' : row.state === 'failed' ? 'error' : 'warning'} />
    </Screen>;
  }

  if (resultsVisible) {
    const back = () => setResultsVisible(false);
    return <Screen header={<ScreenHeader title="Import results" description="Check which files were imported and which need attention." eyebrow="Uploads" onBack={back}
      subtitle={`${uploadTypeDetails[viewModel.mode].format} · ${selectedProvider?.name ?? ''}`} />}
      footer={count > 0 ? <SheetActionFooter>
        <ActionButton label="Review selected files" onPress={back} />
      </SheetActionFooter> : undefined}>
      <UploadResults results={viewModel.fileResults} onOpen={setResultDetail} />
    </Screen>;
  }

  return <>
    <Screen
      edges={['top', 'right', 'left']}
      refreshControl={busy ? undefined : refresh}
      header={<ScreenHeader title="Uploads" description="Import files from your bank or employer." />}
      footer={showWorkspace && count > 0 && !viewModel.isUploading ? <SheetActionFooter>
        <ActionButton label="Add files" icon="plus" variant="secondary" busy={viewModel.isPicking}
          disabled={busy || count >= maxUploadFiles} onPress={viewModel.pickFiles} />
        <ActionButton disabled={busy || !viewModel.canUpload} label={buttonText}
          onPress={async () => { if (await viewModel.upload()) setResultsVisible(true); }} />
      </SheetActionFooter> : undefined}
    >
      <View style={layout.stack}>
        {viewModel.passwordGate === 'checking' && !showWorkspace ? <LoadingSkeleton label="Checking document security" /> : null}
        {viewModel.passwordGate === 'unavailable' ? <FeedbackNotice title="Couldn’t check document security"
          message="Try again before importing documents." variant="panel" actionLabel="Try again"
          onAction={() => { void viewModel.refreshPasswordStatus(); }} /> : null}
        {viewModel.passwordGate === 'required' ? <FeedbackNotice title="Set a document password"
          message="A separate password protects the documents you upload." variant="panel" tone="info"
          actionLabel="Set password" onAction={() => setShowPassword(true)} /> : null}
        {showWorkspace ? <>
          <UploadTabs active={viewModel.mode} onChange={(mode) => changeDestination({ kind: 'mode', mode })} disabled={busy} />
          {notice && !viewModel.isUploading ? <FeedbackNotice {...notice} variant="panel" tone="info" /> : null}
          <UploadProviderField
            label={uploadTypeDetails[viewModel.mode].providerLabel}
            providerId={selectedProvider?.id}
            disabled={busy}
            onPress={() => setProviderSheetVisible(true)}
            expanded={providerSheetVisible}
            value={selectedProvider?.name ?? 'Choose provider'}
          />

          {viewModel.error ? <FeedbackNotice title={viewModel.error} compact /> : null}
          {viewModel.statusMessage ? <FeedbackNotice title={viewModel.statusMessage} tone="info" compact /> : null}
          {!viewModel.isUploading ? (count > 0 ? (
            <UploadFileList files={viewModel.files} mode={viewModel.mode} busy={viewModel.isPicking}
              disabled={viewModel.isUploading} onClear={() => setQueueChange({ kind: 'clear' })}
              onRemove={(file) => setQueueChange({ kind: 'remove', file })} />
          ) : <UploadDropZone mode={viewModel.mode} onPress={viewModel.pickFiles} busy={viewModel.isPicking} disabled={viewModel.isUploading} />) : null}
        </> : null}
        {viewModel.isUploading ? <UploadProgress outcomes={viewModel.progress} /> : null}
        {hasResults && !viewModel.isUploading ? <ActionButton label="View import results" variant="secondary" onPress={() => setResultsVisible(true)} /> : null}
      </View>
    </Screen>
    <UploadProviderSheet mode={viewModel.mode} visible={providerSheetVisible} selectedProviderId={viewModel.providerId} providers={viewModel.providers} onClose={() => setProviderSheetVisible(false)} onSelect={(provider) => changeDestination({ kind: 'provider', provider })} />
    <ConfirmationSheet visible={queueChange !== null} danger
      title={queueChange?.kind === 'remove' ? 'Remove this file?' : 'Clear selected files?'}
      subtitle={queueChange?.kind === 'remove' ? queueChange.file.name : changingDestination
        ? 'Changing the upload type or provider clears this import queue.' : 'This only clears the import queue.'}
      confirmLabel={queueChange?.kind === 'remove' ? 'Remove file' : changingDestination ? 'Clear and change' : 'Clear queue'}
      onCancel={() => setQueueChange(null)} onConfirm={confirmQueueChange}>
      <Text style={{ color: colors.muted }}>Your original files stay on your device.</Text>
    </ConfirmationSheet>
    {showPassword ? <DocumentPasswordDialog client={client} required visible onCancel={() => setShowPassword(false)} onSaved={() => {
      setShowPassword(false);
      viewModel.markPasswordConfigured();
    }} /> : null}
  </>;
}

const layout = StyleSheet.create({ stack: { gap: spacing.md }, row: { flexDirection: 'row', gap: spacing.sm }, fill: { flex: 1 } });
