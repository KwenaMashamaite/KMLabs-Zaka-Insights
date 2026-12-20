import { useState } from 'react';
import { ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Circle, Defs, LinearGradient, Line, Path, Rect, Stop } from 'react-native-svg';
import { chartScale, chartSlots, datePosition } from '../../../shared/charts/chartScale';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';

interface CombinedCreditPlotProps {
  kind: 'bar' | 'line';
  rows: ReadonlyArray<{ date: string; value?: number; target?: number }>;
  targetColor?: string;
  color: string;
  formatValue: (value: number) => string;
  formatTick: (value: number) => string;
}

export function CombinedCreditPlot({ kind, rows, color, formatValue, formatTick, targetColor }: CombinedCreditPlotProps) {
  const { colors } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const [width, setWidth] = useState(0);
  if (!rows.some(({ value }) => value !== undefined && Number.isFinite(value))) {
    return <Text style={[typography.body, { color: colors.muted }]}>No values reported for this period.</Text>;
  }

  const scale = chartScale(rows.map(({ value }) => value), { maximum: kind === 'bar' ? 100 : undefined });
  const slots = chartSlots(rows.map(({ date }) => datePosition(date, 'month')));
  const slotCount = 1 + (slots.at(-1)?.index ?? 0);
  const tickHeight = Math.max(22, 18 * fontScale);
  const height = 142;
  const y = (value: number) => tickHeight + height * scale.fraction(value);
  const baseline = y(0);
  const axisWidth = Math.min(110, Math.max(...scale.ticks.map((value) => formatTick(value).length)) * 7 * fontScale + spacing.sm);
  const step = Math.max(42 * fontScale, (width - axisWidth) / slotCount);
  const plotWidth = slotCount * step;
  const points = rows.map((row, index) => ({
    ...row, x: (slots[index].index + 0.5) * step,
    y: row.value !== undefined && Number.isFinite(row.value) ? y(row.value) : undefined,
    connect: slots[index].connect,
  }));
  const lines: Array<Array<{ x: number; y: number }>> = [];
  let segment: Array<{ x: number; y: number }> | undefined;
  if (kind === 'line') {
    for (const point of points) {
      if (point.y === undefined) { segment = undefined; continue; }
      if (!segment || !point.connect) { segment = []; lines.push(segment); }
      segment.push({ x: point.x, y: point.y });
    }
  }
  const month = new Intl.DateTimeFormat('en-ZA', { month: 'short', timeZone: 'UTC' });

  return (
    <View style={styles.row} onLayout={(event) => setWidth(event.nativeEvent.layout.width)}
      accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
      <View style={{ width: axisWidth, height: height + tickHeight }}>
        {scale.ticks.map((tick) => <Text key={tick} numberOfLines={1} adjustsFontSizeToFit
          style={[typography.caption, styles.tick, { top: y(tick) - tickHeight / 2, height: tickHeight, color: colors.muted }]}>
          {formatTick(tick)}
        </Text>)}
      </View>
      <ScrollView horizontal nestedScrollEnabled style={styles.plot}
        scrollEnabled={width > 0 && plotWidth > width - axisWidth + 1}
        showsHorizontalScrollIndicator={width > 0 && plotWidth > width - axisWidth + 1}>
        <View style={{ width: plotWidth }}>
          <Svg width={plotWidth} height={height + tickHeight + 1}>
            <Defs><LinearGradient id="credit-balance-fill" x1="0" y1="0" x2="0" y2="1">
              <Stop offset="0" stopColor={color} stopOpacity={0.23} />
              <Stop offset="1" stopColor={color} stopOpacity={0.02} />
            </LinearGradient></Defs>
            {scale.ticks.map((tick) => <Line key={tick} x1={0} x2={plotWidth} y1={y(tick)} y2={y(tick)}
              stroke={tick === 0 ? colors.muted : colors.softBorder} strokeDasharray={tick === 0 ? undefined : '4 4'} />)}
            {kind === 'bar' ? points.map((point) => point.y === undefined ? null :
              <Rect key={point.date} x={point.x - Math.min(24, step * 0.27)} y={Math.min(point.y, baseline)}
                width={Math.min(48, step * 0.54)} height={Math.max(1, Math.abs(baseline - point.y))} rx={3} fill={color} />)
              : lines.map((line) => {
                const first = line[0];
                const last = line[line.length - 1];
                const path = line.map(({ x, y: top }, index) => (index ? 'L' : 'M') + x + ' ' + top).join(' ');
                return <SvgLineSegment key={first.x} path={path} first={first.x} last={last.x} baseline={baseline}
                  color={color} points={line} />;
              })}
            {targetColor && points.map(({ date, target, x }) => typeof target === 'number' && Number.isFinite(target) ?
              <Line key={date + '-target'} x1={x - 14} x2={x + 14} y1={y(target)} y2={y(target)} stroke={targetColor}
                strokeWidth={2} strokeDasharray="4 2" /> : null)}
          </Svg>
          {points.map((point) => point.y !== undefined && point.value !== undefined && kind === 'bar' ? (
            <Text key={point.date} numberOfLines={1} adjustsFontSizeToFit style={[typography.compactLabel, styles.label,
              { width: step, left: point.x - step / 2, top: Math.max(0, point.y - tickHeight), color: colors.text }]}>
              {formatValue(point.value)}
            </Text>
          ) : null)}
          <View style={{ height: tickHeight + spacing.xs }}>
            {points.map((point) => <Text key={point.date} numberOfLines={1}
              style={[typography.caption, styles.label, { width: step, left: point.x - step / 2, color: colors.muted }]}>
              {month.format(new Date(point.date.slice(0, 10) + 'T00:00:00Z'))}
            </Text>)}
          </View>
        </View>
      </ScrollView>
    </View>
  );
}

function SvgLineSegment({ path, first, last, baseline, color, points }: {
  path: string; first: number; last: number; baseline: number; color: string;
  points: ReadonlyArray<{ x: number; y: number }>;
}) {
  return <>
    {points.length > 1 ? <Path d={path + ' L' + last + ' ' + baseline + ' L' + first + ' ' + baseline + ' Z'}
      fill="url(#credit-balance-fill)" /> : null}
    <Path d={path} fill="none" stroke={color} strokeWidth={2.5} strokeLinejoin="round" />
    {points.map(({ x, y }) => <Circle key={x} cx={x} cy={y} r={3.5} fill={color} />)}
  </>;
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row' },
  plot: { flex: 1, minWidth: 0 },
  tick: { position: 'absolute', left: 0, right: spacing.xs, textAlign: 'right', textAlignVertical: 'center' },
  label: { position: 'absolute', paddingHorizontal: 2, textAlign: 'center', fontVariant: ['tabular-nums'] },
});
