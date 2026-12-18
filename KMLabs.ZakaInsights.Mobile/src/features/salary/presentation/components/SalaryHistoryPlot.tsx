import { useState } from 'react';
import { ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Line, Rect } from 'react-native-svg';
import { formatChartTick } from '../../../../shared/charts/chartFormatting';
import { chartScale } from '../../../../shared/charts/chartScale';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { salaryMonthLabel, type salaryOverviewMonths } from '../../viewmodels/salaryHistoryOverview';
import { formatCurrency } from '../../viewmodels/salaryPayslipList';
import type { SalaryHistoryPoint } from '../../models/SalaryHistoryPoint';

interface SalaryHistoryPlotProps {
  months: ReturnType<typeof salaryOverviewMonths>;
  series: readonly { id: Exclude<keyof SalaryHistoryPoint, 'month'>; color: string }[];
}

export function SalaryHistoryPlot({ months, series }: SalaryHistoryPlotProps) {
  const spansYears = months[0]?.month.slice(0, 4) !== months.at(-1)?.month.slice(0, 4);
  return <SalaryGroupedPlot series={series} points={months.map(({ month, actual }, index) => ({
    key: month,
    label: salaryMonthLabel(month, false, spansYears && (index === 0 || month.slice(5, 7) === '01')),
    values: series.map(({ id }) => actual?.[id]),
  }))} />;
}

interface SalaryGroupedPlotProps {
  points: readonly { key: string; label: string; caption?: string; emphasised?: boolean; values: readonly (number | undefined)[] }[];
  series: readonly { color: string }[];
}

export function SalaryGroupedPlot({ points, series }: SalaryGroupedPlotProps) {
  const { colors } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const [viewport, setViewport] = useState(0);
  if (!points.length || !series.length) return null;
  const values = points.flatMap((point) => point.values);
  const scale = chartScale(values);
  const ticks = scale.ticks.map((value) => ({ value, label: formatChartTick(value, formatCurrency) }));
  const tickWidth = Math.max(44, Math.max(...ticks.map(({ label }) => label.length)) * 6.5 * fontScale + spacing.sm);
  const top = Math.max(12, 10 * fontScale);
  const height = Math.max(154, (ticks.length - 1) * 20 * fontScale);
  const chartHeight = height + top * 2;
  const step = Math.max(viewport / points.length, 52 * fontScale, series.length * 12 + 8);
  const plotWidth = step * points.length;
  const groupWidth = Math.min(step * 0.8, series.length * 23);
  const barSlot = groupWidth / series.length;
  const y = (value: number) => top + scale.fraction(value) * height;
  const zero = y(0);

  return (
    <View style={styles.axes} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
      <View style={{ width: tickWidth, height: chartHeight }}>
        {ticks.map(({ value, label }) => (
          <Text key={value} numberOfLines={1} adjustsFontSizeToFit style={[typography.caption, styles.tick,
            { top: y(value) - top, height: top * 2, color: colors.muted }]}>{label}</Text>
        ))}
      </View>
      <View style={styles.viewport} onLayout={({ nativeEvent }) => setViewport(nativeEvent.layout.width)}>
        <ScrollView horizontal nestedScrollEnabled directionalLockEnabled showsHorizontalScrollIndicator={viewport > 0 && plotWidth > viewport + 1}>
          <View style={{ width: plotWidth }}>
            <Svg width={plotWidth} height={chartHeight}>
              {ticks.map(({ value }) => (
                <Line key={value} x1={0} x2={plotWidth} y1={y(value)} y2={y(value)}
                  stroke={value === 0 ? colors.border : colors.softBorder} strokeDasharray={value === 0 ? undefined : '3 3'} />
              ))}
              {points.flatMap(({ key, values }, index) => series.map(({ color }, seriesIndex) => {
                const value = values[seriesIndex];
                if (typeof value !== 'number' || !Number.isFinite(value)) return null;
                const seriesKey = `${key}:${seriesIndex}`;
                const x = (index + 0.5) * step - groupWidth / 2 + seriesIndex * barSlot;
                const width = Math.max(1, barSlot - 2);
                return value === 0
                  ? <Line key={seriesKey} x1={x} x2={x + width} y1={zero} y2={zero} stroke={color} strokeWidth={2} />
                  : <Rect key={seriesKey} x={x} y={Math.min(y(value), zero)} width={width}
                    height={Math.abs(y(value) - zero)} fill={color} rx={2} />;
              }))}
            </Svg>
            <View style={styles.months}>
              {points.map(({ key, label, caption, emphasised }) => caption ? (
                <View key={key} style={{ width: step }}>
                  <Text style={[typography.compactLabel, styles.month, { color: colors.text }]}>{label}</Text>
                  <Text style={[typography.caption, styles.month, { color: emphasised ? colors.informationText : colors.muted }]}>{caption}</Text>
                </View>
              ) : (
                <Text key={key} style={[typography.caption, styles.month, { width: step, color: colors.muted }]}>{label}</Text>
              ))}
            </View>
          </View>
        </ScrollView>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  axes: { flexDirection: 'row' },
  tick: { position: 'absolute', left: 0, right: spacing.xs, textAlign: 'right', textAlignVertical: 'center' },
  viewport: { flex: 1, minWidth: 0 },
  months: { flexDirection: 'row' },
  month: { textAlign: 'center', paddingHorizontal: spacing.xs },
});
