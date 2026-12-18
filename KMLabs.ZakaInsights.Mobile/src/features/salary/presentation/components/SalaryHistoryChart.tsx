import { useState } from 'react';
import { StyleSheet, Text } from 'react-native';
import { ChartLegend } from '../../../../shared/charts/ChartLegend';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { SalaryHistoryMetric, SalaryHistoryPoint } from '../../models/SalaryApiTypes';
import { salaryOverviewMetrics, salaryOverviewMonths } from '../../viewmodels/salaryHistoryOverview';
import { SalaryHistoryPlot } from './SalaryHistoryPlot';
import { SalaryMonthlyValues } from './SalaryMonthlyValues';

interface SalaryHistoryChartProps {
  metric: SalaryHistoryMetric;
  points: SalaryHistoryPoint[];
  observed: SalaryHistoryPoint[];
}

export function SalaryHistoryChart({ metric, points, observed }: SalaryHistoryChartProps) {
  const { colors } = useAppTheme();
  const [expanded, setExpanded] = useState(false);
  const palette = { ctc: colors.muted, gross: colors.feedback.success.border, nett: colors.informationText, deductions: colors.feedback.error.border };
  const series = salaryOverviewMetrics(metric).map((entry) => ({ ...entry, color: palette[entry.id] }));
  const months = salaryOverviewMonths(points, observed);
  const latestMonth = observed.at(-1)?.month;
  const title = metric === 'all' ? 'Salary over time' : `${series[0].label} over time`;

  return (
    <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{title}</Text>
      <SalaryHistoryPlot months={months} series={series} />
      <ChartLegend entries={series} />
      {months.some(({ actual }) => !actual) ? (
        <Text style={[typography.caption, { color: colors.muted }]}>Gaps show months without a payslip.</Text>
      ) : null}
      <SalaryMonthlyValues months={months} series={series} latestMonth={latestMonth} expanded={expanded}
        onToggle={() => setExpanded(!expanded)} />
    </Panel>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
