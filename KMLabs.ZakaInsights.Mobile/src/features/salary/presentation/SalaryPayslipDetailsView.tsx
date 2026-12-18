import { usePreventRemove } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import { PaySlip, SalaryLineItemView } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { hasPayslipDocument, payslipLines } from '../viewmodels/salaryPayslipDetails';
import { formatSalaryMonth } from '../viewmodels/salaryPayslipList';
import { useSalaryPayslipDetailsViewModel } from '../viewmodels/useSalaryPayslipDetailsViewModel';
import { SalaryStackParamList } from './SalaryNavigation';
import { SalaryActionSheet } from './components/SalaryActionSheet';
import { SalaryBreakdown } from './components/SalaryBreakdown';
import { SalaryLineItemTable } from './components/SalaryLineItemTable';
import { SalaryPayslipSummary } from './components/SalaryPayslipSummary';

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
  const model = useSalaryPayslipDetailsViewModel(client, paySlip);
  const [sheet, setSheet] = useState<'actions' | 'delete' | null>(null);
  const [deleted, setDeleted] = useState(false);
  const { isDeleting } = model;
  const record = model.state.data;
  const refresh = () => { void model.state.refresh(); };
  const refreshControl = useLoadRefreshControl(model.state.activity, refresh);
  const close = () => { setSheet(null); model.clearError(); };
  const title = formatSalaryMonth(paySlip.salaryMonth);

  usePreventRemove(isDeleting, () => {});
  useEffect(() => { if (deleted && !isDeleting) navigation.goBack(); }, [deleted, isDeleting, navigation]);

  return (
    <Screen refreshControl={isDeleting ? undefined : refreshControl} header={<ScreenHeader title={title} description="Review earnings, deductions and take-home pay."
      eyebrow="Salary" onBack={isDeleting ? undefined : navigation.goBack}
      action={record ? <ActionButton label="Actions" variant="secondary" trailingIcon="chevron-down" disabled={isDeleting}
        onPress={() => { model.clearError(); setSheet('actions'); }} /> : undefined} />}>
      <LoadBoundary state={model.state} loadingLabel="Loading payslip" failureTitle="Couldn’t load the payslip"
        empty={record === null} emptyTitle="Payslip unavailable" emptyMessage="This payslip is no longer available for the selected provider and month."
        onRetry={refresh}>
        {record ? (
          <View style={styles.stack}>
            <SalaryPayslipSummary paySlip={record} />
            <PanelTabs level="nested" label="Payslip line items" value={model.activeLineItemView} options={options} onChange={model.setLineItemView} />
            {model.activeLineItemView === 'breakdown' ? (
              <>
                <SegmentedTabs<'ctc' | 'gross'> label="Breakdown basis" value={model.breakdownBasis} onChange={model.setBreakdownBasis}
                  options={[{ value: 'ctc', label: 'Cost to company', disabled: isDeleting },
                    { value: 'gross', label: 'Gross pay', disabled: isDeleting }]} />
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
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
});
