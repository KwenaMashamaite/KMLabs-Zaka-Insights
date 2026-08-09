import { useMemo, useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StatusBar, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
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
  const { colors, themeMode } = useAppTheme();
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

  return <SafeAreaView edges={['top']} style={styles.safeArea}>
    <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
    <View style={styles.screen}>
      <View style={styles.header}><Text style={styles.headerTitle}>Uploads</Text><Text style={styles.headerCopy}>Add statements, transactions or payslips.</Text></View>
      <UploadTabs active={viewModel.mode} onChange={handleModeChange} styles={styles} />
      <Pressable accessibilityRole="button" onPress={() => setProviderSheetVisible(true)} style={styles.providerField}><View style={styles.providerCopy}><Text style={styles.providerLabel}>{viewModel.providerLabel}</Text><Text style={styles.providerName}>{selectedProvider?.name ?? 'Choose provider'}</Text></View><Text style={styles.providerChevron}>⌄</Text></Pressable>
      <ScrollView contentContainerStyle={styles.bodyContent} style={styles.body} showsVerticalScrollIndicator={false}>
        {viewModel.files.length > 0 ? <UploadFileList files={viewModel.files} mode={viewModel.mode} onAddMore={viewModel.pickFiles} onClear={viewModel.clearFiles} onRemove={viewModel.removeFile} styles={styles} /> : <UploadDropZone mode={viewModel.mode} onPress={viewModel.pickFiles} styles={styles} compact={showResults} />}
        {viewModel.isUploading ? <UploadProgress mode={viewModel.mode} styles={styles} /> : null}
        {showResults ? <UploadResults mode={viewModel.mode} results={viewModel.fileResults} styles={styles} /> : null}
        {viewModel.isLoadingPasswordStatus ? <View style={{ alignItems: 'center', paddingTop: 18 }}><ActivityIndicator color={colors.text} /></View> : null}
        {viewModel.error ? <Text style={styles.errorMessage}>{viewModel.error}</Text> : null}
        {viewModel.statusMessage ? <Text style={styles.statusMessage}>{viewModel.statusMessage}</Text> : null}
      </ScrollView>
      <View style={styles.actionFooter}><Pressable accessibilityRole="button" disabled={uploadDisabled} onPress={() => void viewModel.upload()} style={[styles.uploadButton, uploadDisabled && styles.uploadButtonDisabled]}><Text style={[styles.uploadButtonText, uploadDisabled && styles.uploadButtonDisabledText]}>{buttonText}</Text></Pressable></View>
    </View>
    <UploadProviderSheet label={viewModel.mode === 'payslips' ? 'Payslip provider' : 'Statement bank'} visible={providerSheetVisible} selectedProviderId={viewModel.providerId} providers={viewModel.providers} onClose={() => setProviderSheetVisible(false)} onSelect={viewModel.setProvider} styles={styles} />
    <DocumentPasswordDialog client={client} required visible={!viewModel.isLoadingPasswordStatus && viewModel.isPasswordRequired} onCancel={() => undefined} onSaved={viewModel.markPasswordConfigured} styles={styles} />
  </SafeAreaView>;
}
