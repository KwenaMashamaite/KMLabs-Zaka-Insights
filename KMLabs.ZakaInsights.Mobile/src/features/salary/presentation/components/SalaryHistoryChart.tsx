import { useState } from 'react';
import { ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Line, Rect } from 'react-native-svg';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { SalaryHistoryMetric, SalaryHistoryPoint } from '../../models/SalaryApiTypes';
import { salaryChartDomain, salaryHistoryMetrics } from '../../viewmodels/salaryHistorySeries';
import { formatCurrency, formatSalaryMonth } from '../../viewmodels/salaryPayslipList';

interface SalaryHistoryChartProps {
  metric: SalaryHistoryMetric;
  points: SalaryHistoryPoint[];
  latest?: SalaryHistoryPoint;
  summaryLabel: string;
  summaryValue: string;
}

export function SalaryHistoryChart({ metric, points, latest, summaryLabel, summaryValue }: SalaryHistoryChartProps) {
  const { colors } = useAppTheme();
  const { width } = useWindowDimensions();
  const [showValues, setShowValues] = useState(false);
  const metrics: Array<Exclude<SalaryHistoryMetric, 'all'>> = metric === 'all' ? ['ctc', 'gross', 'nett', 'deductions'] : [metric];
  const { max, min } = salaryChartDomain(points, metrics);
  const chartWidth = Math.max(256, width - spacing.screen * 2 - spacing.lg * 2, points.length * (metrics.length > 1 ? 53 : 45));
  const slot = chartWidth / Math.max(1, points.length);
  const barWidth = Math.min(20, slot * 0.68 / metrics.length);
  const y = (value: number) => 145 - (value - min) / (max - min) * 129;
  const label = (name: SalaryHistoryMetric) => salaryHistoryMetrics.find(({ id }) => id === name)?.label ?? name;
  const palette = { ctc: colors.positive, gross: colors.informationText, nett: colors.text, deductions: colors.border };

  return (
    <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{summaryLabel}</Text>
      <Text style={[typography.body, { color: colors.muted }]}>{summaryValue}</Text>
      <View style={styles.axis}>
        {[min, (min + max) / 2, max].map((value) => <Text key={value} style={[typography.caption, { color: colors.muted }]}>{formatCurrency(value)}</Text>)}
      </View>
      <ScrollView horizontal showsHorizontalScrollIndicator={chartWidth > width - spacing.screen * 2}>
        <View style={{ width: chartWidth }} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
          <Svg width={chartWidth} height={155}>
            {[min, (min + max) / 2, max].map((value) => (
              <Line key={value} x1={0} x2={chartWidth} y1={y(value)} y2={y(value)} stroke={colors.softBorder} />
            ))}
            {points.flatMap((point, index) => metrics.map((name, series) => (
              <Rect key={`${point.month}:${name}`} x={slot * (index + 0.5) + (series - metrics.length / 2) * barWidth}
                y={Math.min(y(0), y(point[name]))} width={Math.max(1, barWidth - 1)}
                height={Math.abs(y(0) - y(point[name]))} rx={1} fill={palette[name]} />
            )))}
          </Svg>
          <View style={styles.row}>
            {points.map((point) => <Text key={point.month} style={[typography.caption, { width: slot, textAlign: 'center', color: colors.muted }]}>
              {new Date(point.month).toLocaleDateString('en-ZA', { month: 'short', timeZone: 'UTC' })}
            </Text>)}
          </View>
        </View>
      </ScrollView>
      <View style={styles.legend}>
        {metrics.map((name) => <View key={name} style={styles.legendItem}>
          <View style={[styles.dot, { backgroundColor: palette[name] }]} />
          <Text style={[typography.caption, { color: colors.text }]}>{label(name)}</Text>
        </View>)}
      </View>
      {latest ? <Text style={[typography.body, { color: colors.text }]}>
        Latest nett pay · {formatSalaryMonth(latest.month)} · {formatCurrency(latest.nett)}
      </Text> : null}
      <ActionButton label={showValues ? 'Hide monthly values' : 'View monthly values'} variant="text" onPress={() => setShowValues(!showValues)} />
      {showValues ? points.map((point) => (
        <View style={styles.stack} key={point.month}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{formatSalaryMonth(point.month)}</Text>
          {metrics.map((name) => <Text key={name} style={[typography.body, { color: colors.text }]}>{label(name)} · {formatCurrency(point[name])}</Text>)}
        </View>
      )) : null}
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  axis: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, justifyContent: 'space-between' },
  row: { flexDirection: 'row' },
  legend: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  legendItem: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  dot: { height: 8, width: 8, borderRadius: 4 },
});
