import { typography } from '../../../theme/layoutTokens';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { Pressable, ScrollView, StatusBar, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { SalaryBreakdownBasis, SalaryLineItemView, PaySlip } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { SalaryStackParamList } from './SalaryNavigation';
import { SalaryActionSheet } from './components/SalaryActionSheet';
import { SalaryBreakdown } from './components/SalaryBreakdown';
import { SalaryChoiceSheet } from './components/SalaryChoiceSheet';
import { SalaryLineItemTable } from './components/SalaryLineItemTable';
import { createSalaryStyles } from './salaryStyles';
import { formatCurrency, formatSalaryMonth } from '../viewmodels/useSalaryPayslipsViewModel';
import { useSalaryPayslipDetailsViewModel } from '../viewmodels/useSalaryPayslipDetailsViewModel';

interface SalaryPayslipDetailsViewProps {
  client: ISalaryApiClient;
  navigation: NativeStackNavigationProp<SalaryStackParamList, 'PayslipDetails'>;
  paySlip: PaySlip;
}

const lineItemTabs: Array<{ id: SalaryLineItemView; label: string }> = [
  { id: 'ctc', label: 'Cost to company' },
  { id: 'earnings', label: 'Earnings' },
  { id: 'deductions', label: 'Deductions' },
  { id: 'breakdown', label: 'Breakdown' },
];

export function SalaryPayslipDetailsView({ client, navigation, paySlip }: SalaryPayslipDetailsViewProps) {
  const { colors, themeMode } = useAppTheme();
  const styles = createSalaryStyles(colors);
  const viewModel = useSalaryPayslipDetailsViewModel(client, paySlip);
  const [basisSheetVisible, setBasisSheetVisible] = useState(false);
  const bonus = paySlip.earnings.filter((item) => item.amount !== 0 && `${item.name} ${item.description ?? ''}`.toLowerCase().includes('bonus')).reduce((sum, item) => sum + item.amount, 0);

  const handleDelete = async () => {
    if (await viewModel.deletePaySlip()) {
      viewModel.closeDelete();
      navigation.goBack();
    }
  };

  return (
    <SafeAreaView edges={['top']} style={{ backgroundColor: colors.background, flex: 1 }}>
      <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
        <View style={styles.detailHeader}>
          <View style={styles.detailHeaderSide}><Pressable accessibilityLabel="Back" onPress={() => navigation.goBack()}><Text style={{ ...typography.subtitle, color: colors.text }}>←</Text></Pressable></View>
          <View><Text style={styles.detailHeaderEyebrow}>{paySlip.provider.toUpperCase()} PAYSLIP</Text><Text style={styles.detailHeaderTitle}>{formatSalaryMonth(paySlip.salaryMonth)}</Text></View>
          <View style={styles.detailHeaderSideRight}><Pressable accessibilityLabel="Payslip actions" onPress={viewModel.openActions}><Text style={{ ...typography.subtitle, color: colors.text }}>⋮</Text></Pressable></View>
        </View>

        <View style={styles.summaryGrid}>
          <Summary label="Cost to company" value={paySlip.costToCompany} styles={styles} />
          {bonus !== 0 ? <Summary label="Bonus" value={bonus} styles={styles} /> : null}
          <Summary label="Gross pay" value={paySlip.grossPay} styles={styles} />
          <Summary label="Total deductions" value={paySlip.totalDeductions} styles={styles} />
          <Summary label="Nett pay" value={paySlip.nettPay} styles={styles} />
        </View>

        <View style={styles.detailTabs}>
          {lineItemTabs.map((tab) => (
            <Pressable key={tab.id} onPress={() => viewModel.setLineItemView(tab.id)} style={[styles.detailTab, viewModel.activeLineItemView === tab.id && styles.detailTabActive]}>
              <Text style={[styles.detailTabText, viewModel.activeLineItemView === tab.id && styles.detailTabTextActive]}>{tab.label}</Text>
            </Pressable>
          ))}
        </View>

        {viewModel.activeLineItemView === 'breakdown' ? (
          <>
            <View style={styles.breakdownControl}><Text style={styles.breakdownControlLabel}>Basis</Text><Pressable onPress={() => setBasisSheetVisible(true)} style={styles.breakdownControlButton}><Text style={styles.breakdownControlText}>{viewModel.breakdownBasis === 'ctc' ? 'CTC' : 'Gross'}</Text><Text style={styles.providerChevron}>⌄</Text></Pressable></View>
            <SalaryBreakdown basis={viewModel.breakdownBasis} colors={colors} paySlip={paySlip} styles={styles} />
          </>
        ) : <SalaryLineItemTable items={getLineItems(paySlip, viewModel.activeLineItemView)} styles={styles} />}
      </ScrollView>

      <SalaryActionSheet
        onCancel={viewModel.closeActions}
        onDelete={viewModel.openDelete}
        onViewDocument={() => {
          viewModel.closeActions();
          navigation.navigate('PayslipDocument', { paySlip });
        }}
        paySlipMonth={formatSalaryMonth(paySlip.salaryMonth)}
        provider={paySlip.provider}
        showViewDocument={paySlip.documentId != null}
        styles={styles}
        visible={viewModel.isActionsVisible}
      />
      <SalaryActionSheet deleteError={viewModel.error} deleting={viewModel.isDeleting} onCancel={viewModel.closeDelete} onDelete={() => void handleDelete()} paySlipMonth={formatSalaryMonth(paySlip.salaryMonth)} provider={paySlip.provider} showDeleteConfirmation showViewDocument={false} styles={styles} visible={viewModel.isDeleteVisible} />
      <SalaryChoiceSheet labelFor={(value) => value === 'ctc' ? 'CTC' : 'Gross'} onClose={() => setBasisSheetVisible(false)} onSelect={(value) => viewModel.setBreakdownBasis(value as SalaryBreakdownBasis)} options={['ctc', 'gross']} selected={viewModel.breakdownBasis} styles={styles} visible={basisSheetVisible} />
    </SafeAreaView>
  );
}

function Summary({ label, styles, value }: { label: string; styles: ReturnType<typeof createSalaryStyles>; value: number }) {
  return <View style={styles.summaryCard}><Text style={styles.summaryLabel}>{label}</Text><Text style={styles.summaryValue}>{formatCurrency(value)}</Text></View>;
}

function getLineItems(paySlip: PaySlip, view: SalaryLineItemView) {
  if (view === 'earnings') {
    return paySlip.earnings;
  }

  if (view === 'deductions') {
    return paySlip.deductions;
  }

  return paySlip.costToCompanyItems;
}
