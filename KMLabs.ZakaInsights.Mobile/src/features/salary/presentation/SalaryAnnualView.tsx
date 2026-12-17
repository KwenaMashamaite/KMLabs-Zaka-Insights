import { useCallback, useState } from 'react';
import type { ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { CartesianChart } from '../../../shared/charts/CartesianChart';
import { datePosition } from '../../../shared/charts/chartScale';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SelectField } from '../../../shared/components/SelectField';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { annualSalaryRows, AnnualSalaryMetric } from '../viewmodels/salaryPayslipDetails';
import { formatCurrency, payslipProviders } from '../viewmodels/salaryPayslipList';
import { SalaryChoiceSheet } from './components/SalaryChoiceSheet';
import { SalaryProviderSheet } from './components/SalaryProviderSheet';
import { createSalaryStyles } from './salaryStyles';

const labels: Record<AnnualSalaryMetric, string> = { ctc: 'CTC', bonus: 'Bonus', gross: 'Gross', deductions: 'Deductions', nett: 'Nett' };
const allMetrics: AnnualSalaryMetric[] = ['ctc', 'bonus', 'gross', 'deductions', 'nett'];

export function SalaryAnnualView({ client, provider, onProviderChange, onBack, workspaceTabs }: {
  client: ISalaryApiClient; provider: string; onProviderChange: (provider: string) => void; onBack?: () => void;
  workspaceTabs: ReactNode;
}) {
  const { colors } = useAppTheme();
  const [sheet, setSheet] = useState<'provider' | 'metric' | null>(null);
  const [metric, setMetric] = useState('all');
  const load = useCallback((signal: AbortSignal) => client.getPaySlips(signal), [client]);
  const state = useLoadBoundary('salary-annual', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const rows = annualSalaryRows(state.data ?? [], provider);
  const metrics = allMetrics.filter((name) => name !== 'bonus' || rows.some((row) => row.bonus !== 0));
  const active = metrics.find((name) => name === metric);
  const visible = active ? [active] : metrics;
  const palette = { ctc: colors.positive, gross: colors.text, bonus: colors.informationText, nett: colors.muted, deductions: colors.error };

  return (
    <Screen header={<ScreenHeader title="Annual salary" eyebrow="Salary history" description="Compare the imported pay totals for each calendar year." onBack={onBack} />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        {workspaceTabs}
        <SelectField label="Provider" value={provider === 'All' ? 'All providers' : provider} expanded={sheet === 'provider'}
          onPress={() => setSheet('provider')} />
        <SelectField label="Metric" value={active ? labels[active] : 'All metrics'} expanded={sheet === 'metric'}
          onPress={() => setSheet('metric')} />
        <LoadBoundary state={state} empty={rows.length === 0} loadingLabel="Loading annual salary" failureTitle="Couldn’t load annual salary"
          emptyTitle="No annual salary data" emptyMessage="Choose another provider or import payslips to see annual totals." onRetry={refresh}>
          <View style={styles.stack}>
            <Panel style={styles.stack}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>All years</Text>
              <Text style={[typography.body, { color: colors.muted }]}>Totals include only imported months.</Text>
              <CartesianChart points={rows.map((row) => ({ key: row.year, label: row.year,
                detailLabel: row.year + ' · ' + row.months + ' of 12 months imported', position: datePosition(row.year, 'year'),
                values: visible.map((name) => row[name]) }))}
                series={visible.map((name) => ({ label: labels[name], color: palette[name] }))}
                unitLabel="Amount (ZAR)" formatValue={formatCurrency} valueLabel="annual values" />
            </Panel>
            {rows.map((row) => <Panel key={row.year} style={styles.stack}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{row.year} · {row.months} of 12 months imported</Text>
              {visible.map((name) => <View key={name} style={styles.axis}>
                <Text style={[typography.body, { color: colors.muted }]}>{labels[name]}</Text>
                <Text style={[typography.body, { color: colors.text }]}>{formatCurrency(row[name])}</Text>
              </View>)}
            </Panel>)}
          </View>
        </LoadBoundary>
      </View>
      {sheet === 'provider' ? <SalaryProviderSheet label="Choose provider" providers={payslipProviders(state.data ?? [])}
        selectedProvider={provider} onSelect={onProviderChange} onClose={() => setSheet(null)} /> : null}
      <SalaryChoiceSheet title="Choose annual metric" visible={sheet === 'metric'} options={['all', ...metrics]} selected={active ?? 'all'}
        styles={createSalaryStyles(colors)} labelFor={(name) => name === 'all' ? 'All metrics' : labels[name as AnnualSalaryMetric]}
        onSelect={setMetric} onClose={() => setSheet(null)} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  axis: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm },
});
