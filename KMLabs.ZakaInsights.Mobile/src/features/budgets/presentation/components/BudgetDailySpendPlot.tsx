import { useState } from 'react';
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Circle, Line, Polyline, Rect } from 'react-native-svg';
import { chartLabelIndices, chartScale } from '../../../../shared/charts/chartScale';
import { formatChartTick } from '../../../../shared/charts/chartFormatting';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { BudgetDailySpendPoint } from '../../models/BudgetDailySpendPoint';
import { formatCurrency } from '../../viewmodels/budgetFormatting';
import { budgetDailyTimeline } from '../../viewmodels/budgetItemOverviewPresentation';

const dateLabel = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', timeZone: 'UTC' });

export function BudgetDailySpendPlot({ points, fromDate, toDate, line }: {
  points: BudgetDailySpendPoint[];
  fromDate?: string;
  toDate?: string;
  line: boolean;
}) {
  const { colors, themeMode } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const [measuredWidth, setMeasuredWidth] = useState(0);
  const timeline = budgetDailyTimeline(points, fromDate, toDate);
  if (!timeline) return null;
  const scale = chartScale(timeline.days.map(({ amount }) => amount));
  const ticks = scale.ticks.map((value) => ({ value, label: formatChartTick(value, formatCurrency) }));
  const axis = Math.min(105, Math.max(38, Math.max(...ticks.map(({ label }) => label.length)) * 6 * fontScale));
  const width = Math.max(1, (measuredWidth || 250) - axis);
  const inset = 5;
  const height = Math.max(145, (ticks.length - 1) * 23 * fontScale);
  const top = Math.max(11, fontScale * 11);
  const y = (amount: number) => top + height * scale.fraction(amount);
  const step = Math.max(0, width - 2 * inset) / timeline.slots;
  const x = (position: number) => inset + (position - timeline.start + 0.5) * step;
  const barWidth = Math.min(24, Math.max(1, step * 0.65));
  const labels = chartLabelIndices(timeline.slots, Math.min(5, Math.max(2, Math.floor(width / (47 * fontScale)))));
  const color = themeMode === 'dark' ? colors.feedback.success.foreground : colors.positive;

  return <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
    onLayout={({ nativeEvent }) => setMeasuredWidth(nativeEvent.layout.width)}>
    <View style={styles.axes}>
      <View style={{ width: axis }}>
        {ticks.map(({ value, label }) => <Text key={value} numberOfLines={1} adjustsFontSizeToFit style={[
          typography.caption, styles.tick, { color: colors.muted, top: y(value) - top, height: top * 2 },
        ]}>{label}</Text>)}
      </View>
      <Svg width={width} height={height + top * 2}>
        {ticks.map(({ value }) => <Line key={value} x1={0} x2={width} y1={y(value)} y2={y(value)}
          stroke={value === 0 ? colors.border : colors.softBorder} strokeDasharray={value === 0 ? undefined : '4 4'} />)}
        {line ? <>
          <Polyline points={timeline.line.map(({ position, amount }) => x(position) + ',' + y(amount)).join(' ')}
            fill="none" stroke={color} strokeWidth={2} strokeLinejoin="round" />
          {timeline.days.filter(({ amount }) => amount > 0).map(({ date, position, amount }) => (
            <Circle key={date} cx={x(position)} cy={y(amount)} r={Math.min(3.5, Math.max(1.5, step * 0.3))}
              fill={color} stroke={colors.surface} strokeWidth={1} />
          ))}
        </> : timeline.days.filter(({ amount }) => amount > 0).map(({ date, position, amount }) => (
          <Rect key={date} x={x(position) - barWidth / 2} y={y(amount)} width={barWidth} height={y(0) - y(amount)} rx={2} fill={color} />
        ))}
      </Svg>
    </View>
    <View style={[styles.dates, { marginStart: axis }]}>
      {labels.map((index, i) => <Text key={index} style={[typography.caption, styles.date, { color: colors.muted,
        textAlign: i === 0 ? 'left' : i === labels.length - 1 ? 'right' : 'center' }]}>
        {dateLabel.format(new Date(timeline.dateAt(timeline.start + index) + 'T12:00:00Z'))}
      </Text>)}
    </View>
  </View>;
}

const styles = StyleSheet.create({
  axes: { flexDirection: 'row' },
  tick: { position: 'absolute', left: 0, right: spacing.xs, textAlign: 'right', textAlignVertical: 'center' },
  dates: { flexDirection: 'row', gap: spacing.xs },
  date: { flex: 1, minWidth: 0 },
});
