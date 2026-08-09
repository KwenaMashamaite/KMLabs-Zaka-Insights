import { Text, View } from 'react-native';
import { Line, Polyline, Svg } from 'react-native-svg';
import { AppColors } from '../../../../theme/appTheme';
import { SalaryHistoryMetric, SalaryHistoryPoint } from '../../models/SalaryApiTypes';
import { salaryHistoryMetrics } from '../../viewmodels/useSalaryHistoryViewModel';
import { SalaryStyles } from '../salaryStyles';

interface SalaryHistoryChartProps {
  metric: SalaryHistoryMetric;
  colors: AppColors;
  points: SalaryHistoryPoint[];
  styles: SalaryStyles;
  summaryLabel: string;
  summaryValue: string;
}

export function SalaryHistoryChart({ colors, metric, points, styles, summaryLabel, summaryValue }: SalaryHistoryChartProps) {
  const visibleMetrics = metric === 'all' ? ['ctc', 'gross', 'nett', 'deductions'] as const : [metric];
  const maxValue = Math.max(1, ...points.flatMap((point) => visibleMetrics.map((name) => point[name])));
  const chartWidth = 328;
  const chartHeight = 180;

  return (
    <View style={styles.chartCard}>
      <View style={styles.chartSummary}>
        <Text style={styles.chartSummaryLabel}>{summaryLabel}</Text>
        <Text style={styles.chartSummaryValue}>{summaryValue}</Text>
      </View>
      {points.length === 0 ? <Text style={styles.emptyCopy}>Imported payslips for the selected period will appear here.</Text> : (
        <>
          <View style={styles.chartPlot}>
            <Text style={[styles.chartAxisLabel, styles.chartAxisTop]}>R50k</Text>
            <Text style={[styles.chartAxisLabel, styles.chartAxisMiddle]}>R25k</Text>
            <Text style={[styles.chartAxisLabel, styles.chartAxisBottom]}>R0</Text>
            <Svg height="180" preserveAspectRatio="none" viewBox={`0 0 ${chartWidth} ${chartHeight}`} width="100%">
              <Line stroke={colors.border} strokeWidth="1" x1="14" x2="314" y1="48" y2="48" />
              <Line stroke={colors.border} strokeWidth="1" x1="14" x2="314" y1="114" y2="114" />
              <Line stroke={colors.border} strokeWidth="1" x1="14" x2="314" y1="180" y2="180" />
              {visibleMetrics.map((name) => (
                <Polyline
                  fill="none"
                  key={name}
                  points={buildPath(points, name, maxValue)}
                  stroke={getSeriesColor(name, colors)}
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  strokeWidth="3"
                />
              ))}
            </Svg>
            <View style={styles.chartMonths}>
              {points.map((point) => <Text key={point.month} style={styles.chartMonth}>{new Date(point.month).toLocaleDateString('en-ZA', { month: 'short' })}</Text>)}
            </View>
          </View>
          <View style={styles.chartLegend}>
            {visibleMetrics.map((name) => (
              <View key={name} style={styles.chartLegendItem}>
                <View style={[styles.chartLegendDot, { backgroundColor: getSeriesColor(name, colors) }]} />
                <Text style={styles.chartLegendText}>{salaryHistoryMetrics.find((item) => item.id === name)?.label}</Text>
              </View>
            ))}
          </View>
        </>
      )}
    </View>
  );
}

function getSeriesColor(metric: Exclude<SalaryHistoryMetric, 'all'>, colors: AppColors): string {
  return metric === 'ctc' ? colors.text : metric === 'gross' ? colors.muted : metric === 'nett' ? colors.border : colors.quiet;
}

function buildPath(points: SalaryHistoryPoint[], metric: Exclude<SalaryHistoryMetric, 'all'>, maxValue: number): string {
  if (points.length === 1) {
    return `14,${180 - (points[0][metric] / maxValue) * 132} 314,${180 - (points[0][metric] / maxValue) * 132}`;
  }

  return points.map((point, index) => {
    const x = 14 + (index / (points.length - 1)) * 300;
    const y = 180 - (point[metric] / maxValue) * 132;
    return `${x},${y}`;
  }).join(' ');
}
