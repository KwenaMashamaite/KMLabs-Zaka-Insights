import { typography } from '../../../theme/layoutTokens';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Alert, ActivityIndicator, Pressable, ScrollView, StatusBar, StyleSheet, Text, View } from 'react-native';
import * as FileSystem from 'expo-file-system/legacy';
import * as Sharing from 'expo-sharing';
import { SafeAreaView } from 'react-native-safe-area-context';
import { AuthSession } from '../../auth/models/AuthSession';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { PaySlip } from '../models/SalaryApiTypes';
import { SalaryStackParamList } from './SalaryNavigation';
import { createSalaryStyles } from './salaryStyles';
import { formatCurrency, formatSalaryMonth } from '../viewmodels/useSalaryPayslipsViewModel';
import { useSalaryDocumentViewModel } from '../viewmodels/useSalaryDocumentViewModel';
import { ISalaryApiClient } from '../services/ISalaryApiClient';

interface SalaryDocumentViewProps {
  client: ISalaryApiClient;
  navigation: NativeStackNavigationProp<SalaryStackParamList, 'PayslipDocument'>;
  paySlip: PaySlip;
  session: AuthSession;
}

export function SalaryDocumentView({ client, navigation, paySlip, session }: SalaryDocumentViewProps) {
  const { colors, themeMode } = useAppTheme();
  const styles = createSalaryStyles(colors);
  const viewModel = useSalaryDocumentViewModel(client, paySlip);
  const items = [...paySlip.earnings, ...paySlip.costToCompanyItems, ...paySlip.deductions];

  return (
    <SafeAreaView edges={['top']} style={{ backgroundColor: colors.background, flex: 1 }}>
      <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
        <View style={styles.detailHeader}>
          <View style={styles.detailHeaderSide}><Pressable accessibilityLabel="Close document" onPress={() => navigation.goBack()}><Text style={{ ...typography.subtitle, color: colors.text }}>×</Text></Pressable></View>
          <View><Text style={styles.detailHeaderEyebrow}>PAYSLIP</Text><Text style={styles.detailHeaderTitle}>{formatSalaryMonth(paySlip.salaryMonth)}</Text></View><View style={styles.detailHeaderSideRight} />
        </View>
        {viewModel.isLoading ? <View style={{ alignItems: 'center', paddingVertical: 24 }}><ActivityIndicator color={colors.text} /></View> : null}
        {viewModel.error ? <Text style={styles.errorMessage}>{viewModel.error}</Text> : null}
        <View style={{ backgroundColor: colors.surface, borderColor: colors.softBorder, borderRadius: 12, borderWidth: 1, marginHorizontal: 20, overflow: 'hidden', padding: 16 }}>
          <View style={{ borderBottomColor: colors.softBorder, borderBottomWidth: 1, paddingBottom: 13 }}><Text style={styles.summaryValue}>{paySlip.provider}</Text><Text style={styles.listRowProvider}>{formatSalaryMonth(paySlip.salaryMonth)}</Text></View>
          <View style={{ borderBottomColor: colors.softBorder, borderBottomWidth: 1, gap: 4, paddingVertical: 13 }}><Text style={styles.listRowProvider}>Employee</Text><Text style={styles.listRowTitle}>{session.profile.name} {session.profile.surname}</Text></View>
          <View style={{ flexDirection: 'row', gap: 8, paddingTop: 13 }}><PreviewTotal label="Gross pay" value={paySlip.grossPay} styles={styles} /><PreviewTotal label="Deductions" value={paySlip.totalDeductions} styles={styles} /><PreviewTotal label="Nett pay" value={paySlip.nettPay} styles={styles} /></View>
          {items.map((item) => <View key={`${item.id}-${item.name}`} style={{ borderBottomColor: colors.softBorder, borderBottomWidth: StyleSheet.hairlineWidth, flexDirection: 'row', justifyContent: 'space-between', paddingVertical: 12 }}><Text style={styles.listRowProvider}>{item.name}</Text><Text style={styles.lineItemAmount}>{formatCurrency(item.amount)}</Text></View>)}
        </View>
        <View style={styles.actionPanelButtons}><Pressable onPress={() => navigation.goBack()} style={styles.actionButton}><Text style={styles.actionButtonText}>Close</Text></Pressable><Pressable disabled={viewModel.isDownloading || viewModel.isLoading || viewModel.document == null} onPress={() => void handleDownload(viewModel.download)} style={[styles.actionButton, { backgroundColor: colors.action, borderColor: colors.action }, (viewModel.isDownloading || viewModel.isLoading || viewModel.document == null) && { opacity: 0.5 }]}><Text style={{ ...typography.contentHeading, color: colors.actionText }}>{viewModel.isDownloading ? 'Preparing…' : '↓ Download'}</Text></Pressable></View>
      </ScrollView>
    </SafeAreaView>
  );
}

async function handleDownload(download: () => Promise<string | null>) {
  try {
    const base64 = await download();
    if (!base64 || !FileSystem.cacheDirectory) {
      return;
    }

    const fileUri = `${FileSystem.cacheDirectory}Payslip_${Date.now()}.pdf`;
    await FileSystem.writeAsStringAsync(fileUri, base64, { encoding: FileSystem.EncodingType.Base64 });

    if (await Sharing.isAvailableAsync()) {
      await Sharing.shareAsync(fileUri, { dialogTitle: 'Download payslip', mimeType: 'application/pdf' });
      return;
    }

    Alert.alert('Download payslip', 'Sharing is not available on this device.');
  } catch (error) {
    Alert.alert('Download payslip', error instanceof Error ? error.message : 'The payslip could not be downloaded.');
  }
}

function PreviewTotal({ label, styles, value }: { label: string; styles: ReturnType<typeof createSalaryStyles>; value: number }) {
  return <View style={{ flex: 1, gap: 4 }}><Text style={styles.listRowProvider}>{label}</Text><Text style={styles.summaryValue}>{formatCurrency(value)}</Text></View>;
}
