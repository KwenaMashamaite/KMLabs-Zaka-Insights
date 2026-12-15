import { usePreventRemove } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { DocumentPasswordDialog } from '../../uploads/presentation/components/DocumentPasswordDialog';
import { createUploadStyles } from '../../uploads/presentation/uploadStyles';
import { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import { PaySlip } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { formatCurrency, formatSalaryMonth } from '../viewmodels/salaryPayslipList';
import { useSalaryDocumentViewModel } from '../viewmodels/useSalaryDocumentViewModel';
import { SalaryStackParamList } from './SalaryNavigation';

interface SalaryDocumentViewProps {
  client: ISalaryApiClient;
  passwordClient: IUploadsApiClient;
  navigation: NativeStackNavigationProp<SalaryStackParamList, 'PayslipDocument'>;
  paySlip: PaySlip;
}

export function SalaryDocumentView({ client, navigation, paySlip, passwordClient }: SalaryDocumentViewProps) {
  const { colors } = useAppTheme();
  const [sheet, setSheet] = useState<'password' | 'share' | null>(null);
  const model = useSalaryDocumentViewModel(client, paySlip);
  const { state, isSharing } = model;
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const title = formatSalaryMonth(paySlip.salaryMonth);
  usePreventRemove(isSharing, () => {});

  return (
    <Screen header={<ScreenHeader title="Payslip PDF" eyebrow="Salary" subtitle={`${paySlip.provider} · ${title}`}
      onBack={isSharing ? undefined : navigation.goBack} />}
      refreshControl={refreshControl}
      footer={<View style={styles.footer}>
        <ActionButton label="Back" variant="secondary" disabled={isSharing} onPress={navigation.goBack} />
        <ActionButton label="Download / share" style={styles.fill} disabled={!model.canShare} busy={isSharing}
          onPress={() => { model.clearShareError(); setSheet('share'); }} />
      </View>}>
      <LoadBoundary state={state} loadingLabel="Loading the original payslip PDF" failureTitle="Couldn’t open the PDF"
        empty={state.data?.kind === 'missing'} emptyTitle="Payslip PDF unavailable"
        emptyMessage="Re-import the original payslip if the retained PDF is missing." onRetry={refresh}>
        {state.data?.kind === 'denied' ? (
          <FeedbackNotice title="You don’t have access to this document" message="Return to your payslips and select an available PDF." variant="panel" />
        ) : state.data?.kind === 'password' ? (
          <FeedbackNotice title="Document password required" message="Set a document password before opening stored documents."
            variant="panel" actionLabel="Set document password" onAction={() => setSheet('password')} />
        ) : state.data?.kind === 'ready' ? (
          <View style={styles.stack}>
            <Panel style={styles.stack}>
              <View style={styles.header}>
                <ControlIcon name="receipt" color={colors.muted} />
                <View style={styles.fill}>
                  <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Original payslip PDF</Text>
                  <Text style={[typography.caption, { color: colors.muted }]}>{paySlip.provider} · {title}</Text>
                </View>
                <ControlIcon name="lock" color={colors.muted} />
              </View>
              <Text style={[typography.body, { color: colors.muted }]}>Use Download / share to save or open the password-protected PDF in another app.</Text>
            </Panel>
            <Panel style={styles.stack}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Imported payslip summary</Text>
              {[
                { label: 'Gross pay', amount: paySlip.grossPay },
                { label: 'Deductions', amount: paySlip.totalDeductions },
                { label: 'Nett pay', amount: paySlip.nettPay },
              ].map(({ label, amount }) => (
                <View style={styles.header} key={label}>
                  <Text style={[typography.body, styles.fill, { color: colors.muted }]}>{label}</Text>
                  <Text style={[typography.body, { color: colors.text }]}>{formatCurrency(amount)}</Text>
                </View>
              ))}
            </Panel>
          </View>
        ) : null}
      </LoadBoundary>
      {sheet === 'password' && state.data?.kind === 'password' ? (
        <DocumentPasswordDialog visible required allowCancel safeErrors client={passwordClient} styles={createUploadStyles(colors)}
          onCancel={() => setSheet(null)} onSaved={() => { setSheet(null); refresh(); }} />
      ) : null}
      <BottomSheet visible={sheet === 'share'} title="Share original PDF" subtitle={`${paySlip.provider} · ${title}`}
        dismissible={!isSharing} onClose={() => setSheet(null)}
        footer={<View style={styles.footer}>
          <ActionButton label="Done" variant="secondary" disabled={isSharing} onPress={() => setSheet(null)} />
          <ActionButton label={isSharing ? 'Preparing PDF…' : 'Open share sheet'} style={styles.fill} busy={isSharing}
            disabled={!model.canShare} onPress={() => { void model.share(); }} />
        </View>}>
        <View style={styles.stack}>
          <FeedbackNotice title="Original password-protected PDF" message="Your device will ask where to save or share it." tone="info" compact />
          {model.shareError ? <FeedbackNotice title={model.shareError} compact /> : null}
        </View>
      </BottomSheet>
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  stack: { gap: spacing.md },
  footer: { flexDirection: 'row', gap: spacing.sm },
  fill: { flex: 1 },
});
