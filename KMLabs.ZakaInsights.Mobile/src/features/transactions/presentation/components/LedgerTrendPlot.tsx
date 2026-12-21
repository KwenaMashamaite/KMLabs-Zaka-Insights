import { useState } from 'react';
import { ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Circle, G, Line, Path, Rect } from 'react-native-svg';
import { chartLabelIndices, chartScale, chartSlots, datePosition } from '../../../../shared/charts/chartScale';
import { formatChartTick } from '../../../../shared/charts/chartFormatting';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { LedgerGraphPoint } from '../../viewmodels/ledgerGraphSeries';

interface LedgerTrendPlotProps {
  points: LedgerGraphPoint[];
  formatTick: (value: number) => string;
  pointLabel: (value: string) => string;
  palette: string[];
  highlighted?: string;
  interval: 'day' | 'month';
  integer?: boolean;
  line?: boolean;
  signed?: boolean;
}

export function LedgerTrendPlot({ points, formatTick, pointLabel, palette, highlighted, interval, integer, line, signed }: LedgerTrendPlotProps) {
  const { colors } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const [viewport, setViewport] = useState(0);
  if (!points.length || !palette.length) return null;
  const scale = chartScale(points.flatMap((point) => point.values), { integer });
  const ticks = scale.ticks.map((value) => ({ value, label: integer ? formatTick(value) : formatChartTick(value, formatTick) }));
  const tickWidth = Math.min(122, Math.max(39, Math.max(...ticks.map(({ label }) => label.length)) * 6 * fontScale + spacing.xs));
  const top = Math.max(12, 10 * fontScale);
  const height = Math.max(162, (ticks.length - 1) * 24 * fontScale);
  const chartHeight = height + 2 * top;
  const y = (value: number) => top + scale.fraction(value) * height;
  const zero = y(0);
  const slots = chartSlots(points.map(({ label }) => datePosition(label, interval)));
  const count = (slots.at(-1)?.index ?? 0) + 1;
  const step = Math.max((viewport || 220) / count, (interval === 'day' ? 14 : 35) * fontScale, palette.length * 12 + 4);
  const width = step * count;
  const groupWidth = Math.min(step * 0.66, palette.length * 24);
  const barWidth = groupWidth / palette.length;
  const x = (index: number) => ((slots[index]?.index ?? index) + 0.5) * step;
  const labelSpacing = (interval === 'day' ? 46 : 36) * Math.max(1, fontScale);
  const maxLabels = Math.max(2, Math.floor(width / labelSpacing));
  const labels = new Set(chartLabelIndices(points.length, maxLabels));
  const labelWidth = Math.min(width, labelSpacing, step * 1.5);

  return (
    <View style={styles.axes} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
      <View style={{ width: tickWidth, height: chartHeight }}>
        {ticks.map(({ value, label }) => <Text key={value} numberOfLines={1} adjustsFontSizeToFit
          style={[typography.caption, styles.tick, { color: colors.muted, top: y(value) - top, height: top * 2 }]}>{label}</Text>)}
      </View>
      <View style={styles.plot} onLayout={({ nativeEvent }) => setViewport(nativeEvent.layout.width)}>
        <ScrollView horizontal nestedScrollEnabled directionalLockEnabled showsHorizontalScrollIndicator={viewport > 0 && width > viewport + 1}>
          <View style={{ width }}>
            <Svg width={width} height={chartHeight}>
              {ticks.map(({ value }) => <Line key={value} x1={0} x2={width} y1={y(value)} y2={y(value)}
                stroke={value === 0 ? colors.border : colors.softBorder} strokeDasharray={value === 0 ? undefined : '4 4'} />)}
              {line ? points.flatMap(({ label, values }, index) => values.map((value, series) => {
                const previous = points[index - 1]?.values[series];
                if (!slots[index]?.connect || !Number.isFinite(value) || typeof previous !== 'number' || !Number.isFinite(previous)) return null;
                const from = x(index - 1);
                const to = x(index);
                return <Path key={label + ':' + series} d={`M${from},${zero} L${from},${y(previous)} L${to},${y(value)} L${to},${zero} Z`}
                  fill={palette[series]} fillOpacity={0.12} />;
              })) : null}
              {points.flatMap(({ label, values }, index) => values.map((value, series) => {
                if (!Number.isFinite(value)) return null;
                const tone = palette[series];
                const paint = signed && value < 0 ? colors.error : tone;
                const key = label + ':' + series;
                const centre = x(index);
                const position = y(value);
                if (!line) {
                  const left = centre - groupWidth / 2 + series * barWidth;
                  const w = Math.max(1, barWidth - (palette.length > 1 ? 2 : 0));
                  return value === 0 ? <Line key={key} x1={left} x2={left + w} y1={zero} y2={zero} stroke={paint} strokeWidth={2} />
                    : <Rect key={key} x={left} y={Math.min(zero, position)} width={w} height={Math.abs(zero - position)} rx={3} fill={paint} />;
                }
                const previous = points[index - 1]?.values[series];
                return <G key={key}>
                  {slots[index]?.connect && typeof previous === 'number' && Number.isFinite(previous) ? <Line x1={x(index - 1)} x2={centre} y1={y(previous)} y2={position}
                    stroke={tone} strokeWidth={2.5} /> : null}
                  {label === highlighted ? <>
                    <Line x1={centre} x2={centre} y1={zero} y2={position} stroke={paint} opacity={0.6} strokeDasharray="3 3" />
                    <Circle cx={centre} cy={position} r={8} fill={paint} opacity={0.25} />
                  </> : null}
                  <Circle cx={centre} cy={position} r={label === highlighted ? 4.5 : 3.3} fill={paint} stroke={colors.solidSurface} strokeWidth={1.4} />
                </G>;
              }))}
            </Svg>
            <View style={{ minHeight: Math.max(34, 31 * fontScale) }}>
              {points.map(({ label }, index) => labels.has(index) ? <Text key={label} numberOfLines={2}
                style={[typography.caption, styles.label, { left: Math.max(0, Math.min(width - labelWidth, x(index) - labelWidth / 2)),
                  width: labelWidth, color: label === highlighted ? palette[0] : colors.muted }]}>{pointLabel(label)}</Text> : null)}
            </View>
          </View>
        </ScrollView>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  axes: { flexDirection: 'row' },
  plot: { flex: 1, minWidth: 0 },
  tick: { position: 'absolute', left: 0, right: spacing.xs, textAlign: 'right', textAlignVertical: 'center' },
  label: { position: 'absolute', textAlign: 'center' },
});
