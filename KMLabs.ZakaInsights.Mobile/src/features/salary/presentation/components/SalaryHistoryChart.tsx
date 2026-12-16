import { StyleSheet, Text } from 'react-native';
import { CartesianChart } from '../../../../shared/charts/CartesianChart';
import { datePosition } from '../../../../shared/charts/chartScale';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { SalaryHistoryMetric, SalaryHistoryPoint } from '../../models/SalaryApiTypes';
import { salaryHistoryMetrics } from '../../viewmodels/salaryHistorySeries';
import { formatCurrency, formatSalaryMonth } from '../../viewmodels/salaryPayslipList';

interface SalaryHistoryChartProps {
  metric: SalaryHistoryMetric;
  points: SalaryHistoryPoint[];
  observed: SalaryHistoryPoint[];
  latest?: SalaryHistoryPoint;
  summaryLabel: string;
  summaryValue: string;
}

export function SalaryHistoryChart({ metric, points, observed, latest, summaryLabel, summaryValue }: SalaryHistoryChartProps) {
  const { colors } = useAppTheme();
  const metrics: Array<Exclude<SalaryHistoryMetric, 'all'>> = metric === 'all' ? ['ctc', 'gross', 'nett', 'deductions'] : [metric];
  const label = (name: SalaryHistoryMetric) => salaryHistoryMetrics.find(({ id }) => id === name)?.label ?? name;
  const observedMonths = new Set(observed.map(({ month }) => month));
  const palette = { ctc: colors.positive, gross: colors.informationText, nett: colors.text, deductions: colors.error };

  return (
    <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{summaryLabel}</Text>
      <Text style={[typography.body, { color: colors.muted }]}>{summaryValue}</Text>
      <CartesianChart points={points.map((point) => ({ key: point.month,
        label: formatSalaryMonth(point.month), position: datePosition(point.month, 'month'),
        values: metrics.map((name) => observedMonths.has(point.month) ? point[name] : undefined) }))}
        series={metrics.map((name) => ({ label: label(name), color: palette[name] }))}
        unitLabel="Amount (ZAR) · Gaps are months without imported payslips" formatValue={formatCurrency} valueLabel="monthly values" />
      {latest ? <Text style={[typography.body, { color: colors.text }]}>
        Latest nett pay · {formatSalaryMonth(latest.month)} · {formatCurrency(latest.nett)}
      </Text> : null}
    </Panel>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.sm } });
