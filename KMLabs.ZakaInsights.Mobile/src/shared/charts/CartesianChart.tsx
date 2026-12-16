import { useState } from 'react';
import { ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Circle, G, Line, Rect } from 'react-native-svg';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';
import { ActionButton } from '../components/ActionButton';
import { formatChartTick } from './chartFormatting';
import { ChartLegend, type ChartSeriesKey } from './ChartLegend';
import { chartLabelIndices, chartScale, chartSlots } from './chartScale';

export interface CartesianChartPoint {
  key: string;
  label: string;
  detailLabel?: string;
  position?: number;
  values: readonly (number | null | undefined)[];
}

interface CartesianChartSeries {
  label: string;
  color: string;
  kind?: 'bar' | 'line' | 'dash' | 'marker';
}

interface CartesianChartProps {
  points: readonly CartesianChartPoint[];
  series: readonly CartesianChartSeries[];
  formatValue: (value: number) => string;
  formatTick?: (value: number) => string;
  unitLabel: string;
  valueLabel?: string;
  maximum?: number;
  integer?: boolean;
  initiallyShowValues?: boolean;
}

const barShapes: NonNullable<ChartSeriesKey['shape']>[] = ['bar', 'outline', 'dashedBar', 'barDot', 'outlineDot'];

const isValue = (value: number | null | undefined): value is number => typeof value === 'number' && Number.isFinite(value);

export function CartesianChart({
  points, series, formatValue, formatTick = (value) => formatChartTick(value, formatValue), unitLabel, valueLabel = 'chart values',
  maximum, integer, initiallyShowValues = false,
}: CartesianChartProps) {
  const { colors } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const [plotAreaWidth, setPlotAreaWidth] = useState(0);
  const [showValues, setShowValues] = useState(initiallyShowValues);
  if (!points.length || !series.length) return null;
  const values = points.flatMap((point) => point.values.filter(isValue));
  if (!values.length) return <Text style={[typography.body, { color: colors.muted }]}>No values are available to plot.</Text>;
  const scale = chartScale(values, { maximum, integer });
  const labels = scale.ticks.map(formatTick);
  const tickWidth = Math.min(145, Math.max(42, Math.max(...labels.map((value) => value.length)) * 6 * fontScale + 8));
  const top = Math.max(12, 9 * fontScale);
  const plotHeight = Math.max(165, (scale.ticks.length - 1) * 22 * fontScale) + top * 2;
  const height = plotHeight - 2 * top;
  const y = (value: number) => top + height * scale.fraction(value);
  const slots = chartSlots(points.map((point) => point.position));
  const slotCount = slots[slots.length - 1].index + 1;
  const barCount = series.filter(({ kind }) => !kind || kind === 'bar').length;
  const step = Math.min(120 * fontScale, Math.max(plotAreaWidth / slotCount, Math.min(94, 48 * fontScale), barCount * 11 + 10));
  const plotWidth = Math.max(plotAreaWidth, step * slotCount);
  const centre = (index: number) => (slots[index].index + 0.5) * step + (plotWidth - step * slotCount) / 2;
  const barWidth = Math.min(28, step * 0.7 / Math.max(barCount, 1));
  let patternIndex = 0;
  const legendEntries = series.map(({ label, color, kind = 'bar' }) => ({
    label, color, shape: kind === 'bar' ? barShapes[patternIndex++ % barShapes.length] : kind === 'marker' ? 'dash' : kind,
  }));
  const labelled = new Set(chartLabelIndices(points.length, Math.max(2, Math.floor(plotWidth / (55 * fontScale)))));
  return <View style={styles.stack}>
    <Text style={[typography.caption, { color: colors.muted }]}>{unitLabel}</Text>
    <View style={styles.axes} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
      <View style={{ width: tickWidth, height: plotHeight }}>
        {scale.ticks.map((tick, index) =>
          <Text key={tick} style={[typography.caption, styles.tick, { color: colors.muted, top: y(tick) - top, height: top * 2 }]}
            adjustsFontSizeToFit numberOfLines={1}>{labels[index]}</Text>)}
      </View>
      <View style={styles.plotArea} onLayout={(event) => setPlotAreaWidth(event.nativeEvent.layout.width)}>
        <ScrollView horizontal showsHorizontalScrollIndicator={plotWidth > plotAreaWidth + 1}>
          <View style={{ width: plotWidth }}>
            <Svg width={plotWidth} height={plotHeight}>
              {scale.ticks.map((tick) => <Line key={tick} x1={0} x2={plotWidth} y1={y(tick)} y2={y(tick)}
                stroke={tick === 0 ? colors.muted : colors.softBorder} strokeWidth={tick === 0 ? 1.3 : 1} />)}
              {points.flatMap((point, pointIndex) => {
                let barIndex = 0;
                return series.map(({ kind = 'bar', color }, seriesIndex) => {
                  const value = point.values[seriesIndex];
                  const key = point.key + ':' + seriesIndex;
                  const x = centre(pointIndex);
                  if (kind === 'bar') {
                    const left = x + (barIndex++ - barCount / 2) * barWidth;
                    if (!isValue(value)) return null;
                    const shape = legendEntries[seriesIndex].shape;
                    const outlined = shape === 'outline' || shape === 'dashedBar' || shape === 'outlineDot';
                    const dash = shape === 'dashedBar' ? '3 2' : undefined;
                    const barHeight = Math.abs(y(value) - y(0));
                    if (value === 0) return <Line key={key} x1={left} x2={left + barWidth - 1} y1={y(0)} y2={y(0)}
                      stroke={color} strokeWidth={2} strokeDasharray={dash} />;
                    return <G key={key}>
                      <Rect x={left} y={Math.min(y(0), y(value))} width={Math.max(1, barWidth - 1)} height={barHeight}
                        rx={1} fill={outlined ? 'none' : color} stroke={outlined ? color : undefined} strokeWidth={1.5}
                        strokeDasharray={dash} />
                      {barHeight > 8 && (shape === 'barDot' || shape === 'outlineDot') ?
                        <Circle cx={left + (barWidth - 1) / 2} cy={(y(0) + y(value)) / 2} r={2}
                          fill={shape === 'barDot' ? colors.surface : color} /> : null}
                    </G>;
                  }
                  if (!isValue(value)) return null;
                  if (kind === 'marker') return <Line key={key} x1={x - step * 0.26} x2={x + step * 0.26}
                    y1={y(value)} y2={y(value)} stroke={color} strokeWidth={2} strokeDasharray="4 2" />;
                  const previous = pointIndex > 0 ? points[pointIndex - 1].values[seriesIndex] : undefined;
                  return <G key={key}>
                    {isValue(previous) && slots[pointIndex].connect ? <Line x1={centre(pointIndex - 1)} x2={x}
                      y1={y(previous)} y2={y(value)} stroke={color} strokeWidth={2} strokeDasharray={kind === 'dash' ? '4 3' : undefined} /> : null}
                    <Circle cx={x} cy={y(value)} r={3} fill={color} />
                  </G>;
                });
              })}
            </Svg>
            <View style={{ minHeight: Math.max(36, 36 * fontScale) }}>
              {points.map(({ key, label }, index) => labelled.has(index)
                ? <Text key={key} style={[typography.caption, styles.pointLabel, { left: centre(index) - step / 2, width: step, color: colors.muted }]}
                  numberOfLines={2}>{label}</Text> : null)}
            </View>
          </View>
        </ScrollView>
      </View>
    </View>
    <ChartLegend entries={legendEntries} />
    <ActionButton label={(showValues ? 'Hide ' : 'View ') + valueLabel} variant="text" onPress={() => setShowValues(!showValues)} />
    {showValues ? points.map(({ key, label, detailLabel, values: pointValues }) =>
      <View key={key} style={[styles.value, { borderColor: colors.softBorder }]}>
        <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.text }]}>{detailLabel ?? label}</Text>
        {series.map(({ label: seriesLabel }, index) => {
          const value = pointValues[index];
          return <View key={seriesLabel} style={styles.reading}>
            <Text style={[typography.body, styles.readingLabel, { color: colors.muted }]}>{seriesLabel}</Text>
            <Text style={[typography.body, styles.readingValue, { color: colors.text }]}>{isValue(value) ? formatValue(value) : 'Unavailable'}</Text>
          </View>;
        })}
      </View>) : null}
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm }, axes: { flexDirection: 'row' }, plotArea: { flex: 1, minWidth: 0 },
  tick: { position: 'absolute', left: 0, right: spacing.xs, textAlign: 'right', textAlignVertical: 'center' },
  pointLabel: { position: 'absolute', textAlign: 'center', paddingHorizontal: 2 },
  value: { gap: spacing.xs, borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  reading: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.xs },
  readingLabel: { flexShrink: 1 }, readingValue: { textAlign: 'right', flexShrink: 1 },
});
