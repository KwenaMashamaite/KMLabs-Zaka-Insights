import { useCallback, useState } from 'react';
import { ScrollView, StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import Svg, { Line, Rect } from 'react-native-svg';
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

export function SalaryAnnualView({ client, provider, onProviderChange, onBack }: {
  client: ISalaryApiClient; provider: string; onProviderChange: (provider: string) => void; onBack: () => void;
}) {
  const { colors } = useAppTheme();
  const { width } = useWindowDimensions();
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
  const values = rows.flatMap((row) => visible.map((name) => row[name]));
  const high = Math.max(1, ...values);
  const low = Math.min(0, ...values);
  const chartWidth = Math.max(250, width - spacing.screen * 2 - spacing.lg * 2, rows.length * 85);
  const step = chartWidth / Math.max(1, rows.length);
  const bar = Math.min(18, step * 0.7 / visible.length);
  const y = (value: number) => 145 - (value - low) / (high - low) * 130;
  const palette = { ctc: colors.positive, gross: colors.text, bonus: colors.informationText, nett: colors.border, deductions: colors.muted };

  return (
    <Screen header={<ScreenHeader title="Annual salary" eyebrow="Salary history" subtitle="Imported totals by calendar year" onBack={onBack} />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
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
              <View style={styles.axis}>
                {[low, (low + high) / 2, high].map((tick) => <Text key={tick} style={[typography.caption, { color: colors.muted }]}>{formatCurrency(tick)}</Text>)}
              </View>
              <ScrollView horizontal>
                <View style={{ width: chartWidth }} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
                  <Svg width={chartWidth} height={155}>
                    {[low, 0, high].filter((value, index, ticks) => ticks.indexOf(value) === index).map((value) => (
                      <Line key={value} x1={0} x2={chartWidth} y1={y(value)} y2={y(value)} stroke={colors.softBorder} />
                    ))}
                    {rows.flatMap((row, index) => visible.map((name, series) => (
                      <Rect key={`${row.year}:${name}`} x={step * (index + 0.5) + (series - visible.length / 2) * bar}
                        y={Math.min(y(0), y(row[name]))} width={Math.max(1, bar - 1)} height={Math.abs(y(0) - y(row[name]))} fill={palette[name]} />
                    )))}
                  </Svg>
                  <View style={styles.line}>{rows.map(({ year }) => <Text key={year} style={[typography.caption, { width: step, textAlign: 'center', color: colors.muted }]}>{year}</Text>)}</View>
                </View>
              </ScrollView>
              <View style={styles.legend}>{visible.map((name) => <View key={name} style={styles.line}>
                <View style={[styles.dot, { backgroundColor: palette[name] }]} /><Text style={[typography.caption, { color: colors.text }]}>{labels[name]}</Text>
              </View>)}</View>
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
  line: { flexDirection: 'row', alignItems: 'center' },
  legend: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  dot: { width: 8, height: 8, borderRadius: 4, marginRight: spacing.xs },
});
