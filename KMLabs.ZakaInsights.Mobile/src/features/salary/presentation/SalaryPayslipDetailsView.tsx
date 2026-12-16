import { usePreventRemove } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { SelectField } from '../../../shared/components/SelectField';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { PaySlip, SalaryLineItemView } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { hasPayslipDocument, payslipBonus, payslipLines } from '../viewmodels/salaryPayslipDetails';
import { formatCurrency, formatSalaryMonth } from '../viewmodels/salaryPayslipList';
import { useSalaryPayslipDetailsViewModel } from '../viewmodels/useSalaryPayslipDetailsViewModel';
import { SalaryStackParamList } from './SalaryNavigation';
import { SalaryActionSheet } from './components/SalaryActionSheet';
import { SalaryBreakdown } from './components/SalaryBreakdown';
import { SalaryChoiceSheet } from './components/SalaryChoiceSheet';
import { SalaryLineItemTable } from './components/SalaryLineItemTable';
import { createSalaryStyles } from './salaryStyles';

interface SalaryPayslipDetailsViewProps {
  client: ISalaryApiClient;
  navigation: NativeStackNavigationProp<SalaryStackParamList, 'PayslipDetails'>;
  paySlip: PaySlip;
  onDeleted: (record: PaySlip) => void;
}

const options: Array<{ value: SalaryLineItemView; label: string }> = [
  { value: 'ctc', label: 'CTC' }, { value: 'earnings', label: 'Earnings' },
  { value: 'deductions', label: 'Deductions' }, { value: 'breakdown', label: 'Breakdown' },
];

export function SalaryPayslipDetailsView({ client, navigation, paySlip, onDeleted }: SalaryPayslipDetailsViewProps) {
  const { colors } = useAppTheme();
  const model = useSalaryPayslipDetailsViewModel(client, paySlip);
  const [sheet, setSheet] = useState<'basis' | 'actions' | 'delete' | null>(null);
  const [deleted, setDeleted] = useState(false);
  const { isDeleting } = model;
  const record = model.state.data;
  const refresh = () => { void model.state.refresh(); };
  const refreshControl = useLoadRefreshControl(model.state.activity, refresh);
  const close = () => { setSheet(null); model.clearError(); };
  const title = formatSalaryMonth(paySlip.salaryMonth);
  const bonus = record ? payslipBonus(record) : 0;

  usePreventRemove(isDeleting, () => {});
  useEffect(() => { if (deleted && !isDeleting) navigation.goBack(); }, [deleted, isDeleting, navigation]);

  return (
    <Screen refreshControl={isDeleting ? undefined : refreshControl} header={<ScreenHeader title={title} description="Review earnings, deductions and take-home pay." subtitle={`${paySlip.provider} payslip`}
      eyebrow="Salary" onBack={isDeleting ? undefined : navigation.goBack}
      action={record ? <ActionButton label="Actions" variant="secondary" disabled={isDeleting}
        onPress={() => { model.clearError(); setSheet('actions'); }} /> : undefined} />}>
      <LoadBoundary state={model.state} loadingLabel="Loading payslip" failureTitle="Couldn’t load the payslip"
        empty={record === null} emptyTitle="Payslip unavailable" emptyMessage="This payslip is no longer available for the selected provider and month."
        onRetry={refresh}>
        {record ? (
          <View style={styles.stack}>
            <View style={styles.grid}>
              <Summary label="Cost to company" value={record.costToCompany} />
              {bonus !== 0 ? <Summary label="Bonus" value={bonus} /> : null}
              <Summary label="Gross pay" value={record.grossPay} />
              <Summary label="Total deductions" value={record.totalDeductions} />
              <Summary label="Nett pay" value={record.nettPay} />
            </View>
            <SegmentedTabs compact label="Payslip line items" value={model.activeLineItemView} options={options} onChange={model.setLineItemView} />
            {model.activeLineItemView === 'breakdown' ? (
              <>
                <SelectField label="Breakdown basis" value={model.breakdownBasis === 'ctc' ? 'Cost to company' : 'Gross pay'}
                  expanded={sheet === 'basis'} onPress={() => setSheet('basis')} />
                <SalaryBreakdown basis={model.breakdownBasis} paySlip={record} />
              </>
            ) : <SalaryLineItemTable items={payslipLines(record, model.activeLineItemView)}
              title={model.activeLineItemView === 'ctc' ? 'Cost to company' : model.activeLineItemView === 'earnings' ? 'Earnings' : 'Deductions'} />}
          </View>
        ) : null}
      </LoadBoundary>
      {sheet === 'actions' && record ? <SalaryActionSheet visible paySlipMonth={title} provider={record.provider}
        onCancel={close} onDelete={() => setSheet('delete')}
        onViewDocument={hasPayslipDocument(record) ? () => { close(); navigation.navigate('PayslipDocument', { paySlip: record }); } : undefined} /> : null}
      {sheet === 'delete' && record ? <SalaryActionSheet visible showDeleteConfirmation paySlipMonth={title} provider={record.provider}
        hasRetainedPdf={hasPayslipDocument(record)} deleting={isDeleting} deleteError={model.error} onCancel={close}
        onDelete={async () => { if (await model.deletePaySlip()) { onDeleted(record); close(); setDeleted(true); } }} /> : null}
      <SalaryChoiceSheet title="Breakdown basis" labelFor={(value) => value === 'ctc' ? 'Cost to company' : 'Gross pay'}
        visible={sheet === 'basis'} onClose={close}
        onSelect={(value) => { if (value === 'ctc' || value === 'gross') model.setBreakdownBasis(value); }}
        options={['ctc', 'gross']} selected={model.breakdownBasis} styles={createSalaryStyles(colors)} />
    </Screen>
  );
}

function Summary({ label, value }: { label: string; value: number }) {
  const { colors } = useAppTheme();
  return (
    <Panel style={styles.summary}>
      <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
      <Text style={[typography.contentHeading, { color: colors.text }]}>{formatCurrency(value)}</Text>
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  summary: { flexBasis: 132, flexGrow: 1, gap: spacing.xs },
});
