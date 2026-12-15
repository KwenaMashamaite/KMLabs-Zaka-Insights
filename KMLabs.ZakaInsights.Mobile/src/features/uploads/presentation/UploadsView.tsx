import { useMemo, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SelectField } from '../../../shared/components/SelectField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../shared/feedback/LoadingSkeleton';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { AuthSession } from '../../auth/models/AuthSession';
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
import { createUploadStyles } from './uploadStyles';
import { useUploadsViewModel } from '../viewmodels/useUploadsViewModel';

type QueueChange = { kind: 'mode'; mode: UploadMode } | { kind: 'provider'; provider: string }
  | { kind: 'clear' } | { kind: 'remove'; file: UploadFile };

interface UploadsViewProps {
  session: AuthSession;
}

export function UploadsView({ session }: UploadsViewProps) {
  const { colors } = useAppTheme();
  const styles = createUploadStyles(colors);
  const client = useMemo(
    () => new UploadsApiClient(createAuthenticatedApiHttpClient(session.accessToken)),
    [session.accessToken],
  );
  const viewModel = useUploadsViewModel(client);
  const [providerSheetVisible, setProviderSheetVisible] = useState(false);
  const [showPassword, setShowPassword] = useState(false);
  const [queueChange, setQueueChange] = useState<QueueChange | null>(null);
  const refresh = useLoadRefreshControl(viewModel.passwordStatus.activity, () => { void viewModel.refreshPasswordStatus(); });
  const selectedProvider = viewModel.providers.find((provider) => provider.id === viewModel.providerId) ?? viewModel.providers[0];
  const showResults = viewModel.fileResults.length > 0;
  const showWorkspace = viewModel.passwordStatus.data?.isSet === true;
  const busy = viewModel.isUploading || viewModel.isPicking;
  const count = viewModel.files.length;
  const buttonText = viewModel.isUploading ? 'Importing files…' : count > 0 ? `Import ${count} ${count === 1 ? 'file' : 'files'}` : 'Import files';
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

  return <>
    <Screen
      edges={['top', 'right', 'left']}
      refreshControl={busy ? undefined : refresh}
      header={<ScreenHeader title="Uploads" showBrand subtitle="Import statements, transactions and payslips." />}
      footer={<ActionButton busy={viewModel.isUploading} disabled={busy || !viewModel.canUpload} label={buttonText} onPress={() => void viewModel.upload()} />}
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
        <SelectField
          label={uploadTypeDetails[viewModel.mode].providerLabel}
          disabled={busy}
          onPress={() => setProviderSheetVisible(true)}
          expanded={providerSheetVisible}
          value={selectedProvider?.name ?? 'Choose provider'}
        />

        {viewModel.error ? <FeedbackNotice title={viewModel.error} compact /> : null}
        {viewModel.statusMessage ? <FeedbackNotice title={viewModel.statusMessage} tone="info" compact /> : null}
        {count > 0 ? (
          <UploadFileList files={viewModel.files} mode={viewModel.mode} onAddMore={viewModel.pickFiles} busy={viewModel.isPicking}
            disabled={viewModel.isUploading} onClear={() => setQueueChange({ kind: 'clear' })}
            onRemove={(file) => setQueueChange({ kind: 'remove', file })} />
        ) : <UploadDropZone mode={viewModel.mode} onPress={viewModel.pickFiles} busy={viewModel.isPicking} disabled={viewModel.isUploading} />}
        {viewModel.isUploading ? <UploadProgress mode={viewModel.mode} styles={styles} /> : null}
        {showResults ? <UploadResults mode={viewModel.mode} results={viewModel.fileResults} styles={styles} /> : null}
        </> : null}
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

const layout = StyleSheet.create({ stack: { gap: spacing.md } });
