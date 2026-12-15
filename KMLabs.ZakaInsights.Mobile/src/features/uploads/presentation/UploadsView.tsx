import { useMemo, useState } from 'react';
import { ActivityIndicator, ScrollView, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SelectField } from '../../../shared/components/SelectField';
import { spacing } from '../../../theme/layoutTokens';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { AuthSession } from '../../auth/models/AuthSession';
import { UploadMode } from '../models/UploadApiTypes';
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
  const selectedProvider = viewModel.providers.find((provider) => provider.id === viewModel.providerId) ?? viewModel.providers[0];
  const showResults = viewModel.fileResults.length > 0;
  const buttonText = viewModel.isUploading
    ? viewModel.mode === 'statements' ? 'Uploading statements…' : viewModel.mode === 'transactions' ? 'Uploading transactions…' : 'Uploading payslip…'
    : viewModel.mode === 'statements'
      ? viewModel.files.length === 1 ? 'Upload statement' : 'Upload statements'
      : viewModel.mode === 'transactions' ? 'Upload transactions' : viewModel.files.length === 1 ? 'Upload payslip' : 'Upload payslips';
  const uploadDisabled = viewModel.isUploading || viewModel.isLoadingPasswordStatus || viewModel.isPasswordRequired || viewModel.files.length === 0;

  const handleModeChange = (mode: UploadMode) => {
    viewModel.setMode(mode);
    setProviderSheetVisible(false);
  };

  return <>
    <Screen
      edges={['top', 'right', 'left']}
      scroll={false}
      contentStyle={{ paddingHorizontal: 0, paddingBottom: 0 }}
      header={<ScreenHeader title="Uploads" subtitle="Add statements, transactions or payslips." />}
      footer={<ActionButton busy={viewModel.isUploading} disabled={uploadDisabled} label={buttonText} onPress={() => void viewModel.upload()} />}
    >
      <UploadTabs active={viewModel.mode} onChange={handleModeChange} />
      <View style={{ paddingHorizontal: spacing.screen }}>
        <SelectField
          label={viewModel.providerLabel}
          onPress={() => setProviderSheetVisible(true)}
          expanded={providerSheetVisible}
          value={selectedProvider?.name ?? 'Choose provider'}
        />
      </View>
      <ScrollView contentContainerStyle={styles.bodyContent} style={styles.body} showsVerticalScrollIndicator={false}>
        {viewModel.files.length > 0 ? <UploadFileList files={viewModel.files} mode={viewModel.mode} onAddMore={viewModel.pickFiles} onClear={viewModel.clearFiles} onRemove={viewModel.removeFile} styles={styles} /> : <UploadDropZone mode={viewModel.mode} onPress={viewModel.pickFiles} styles={styles} compact={showResults} />}
        {viewModel.isUploading ? <UploadProgress mode={viewModel.mode} styles={styles} /> : null}
        {showResults ? <UploadResults mode={viewModel.mode} results={viewModel.fileResults} styles={styles} /> : null}
        {viewModel.isLoadingPasswordStatus ? <View style={{ alignItems: 'center', paddingTop: 18 }}><ActivityIndicator color={colors.text} /></View> : null}
        {viewModel.error ? <Text style={styles.errorMessage}>{viewModel.error}</Text> : null}
        {viewModel.statusMessage ? <Text style={styles.statusMessage}>{viewModel.statusMessage}</Text> : null}
      </ScrollView>
    </Screen>
    <UploadProviderSheet label={viewModel.mode === 'payslips' ? 'Payslip provider' : 'Statement bank'} visible={providerSheetVisible} selectedProviderId={viewModel.providerId} providers={viewModel.providers} onClose={() => setProviderSheetVisible(false)} onSelect={viewModel.setProvider} styles={styles} />
    <DocumentPasswordDialog client={client} required visible={!viewModel.isLoadingPasswordStatus && viewModel.isPasswordRequired} onCancel={() => undefined} onSaved={viewModel.markPasswordConfigured} styles={styles} />
  </>;
}
