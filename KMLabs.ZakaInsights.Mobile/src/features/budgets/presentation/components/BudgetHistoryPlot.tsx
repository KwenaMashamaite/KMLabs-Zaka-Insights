import { useState } from 'react';
import { ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Circle, Defs, G, Line, LinearGradient, Polygon, Polyline, Rect, Stop } from 'react-native-svg';
import { chartScale } from '../../../../shared/charts/chartScale';
import { formatChartTick } from '../../../../shared/charts/chartFormatting';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { formatCurrency, formatMonth } from '../../viewmodels/budgetFormatting';
import type { SpendingHistoryChart, SpendingHistoryRow } from '../../viewmodels/recurringBudgetHistory';

const monthOnly = new Intl.DateTimeFormat('en-ZA', { month: 'short', timeZone: 'UTC' });

export function BudgetHistoryPlot({ rows, mode }: { rows: SpendingHistoryRow[]; mode: SpendingHistoryChart }) {
  const { colors, themeMode } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const [width, setWidth] = useState(0);
  const spent = themeMode === 'dark' ? colors.feedback.success.foreground : colors.positive;
  const budget = colors.informationText;
  const compare = mode === 'comparison';
  const sameYear = rows.every(row => row.month.slice(0, 4) === rows[0]?.month.slice(0, 4));
  const scale = chartScale(rows.flatMap(row => compare ? [row.spent, row.budgeted] : [row.spent]));
  const ticks = scale.ticks.map(value => ({ value, label: formatChartTick(value, formatCurrency) }));
  const axis = Math.min(100, Math.max(39, ...ticks.map(t => t.label.length * 6 * fontScale)));
  const available = Math.max(1, (width || 280) - axis);
  const plot = Math.max(available, rows.length * 66 * fontScale);
  const step = plot / Math.max(1, rows.length);
  const height = Math.max(150, (ticks.length - 1) * 29 * fontScale);
  const inset = 22 * Math.max(1, fontScale);
  const x = (i: number) => (i + 0.5) * step;
  const y = (amount: number) => inset + height * scale.fraction(amount);
  const zero = y(0);
  const barWidth = Math.min(28, step * (compare ? 0.25 : 0.52));
  const line = rows.map((row, i) => x(i) + ',' + y(row.spent)).join(' ');
  const bar = (value: number, centre: number, color: string) => value !== 0
    ? <Rect x={centre - barWidth / 2} y={Math.min(zero, y(value))} width={barWidth}
      height={Math.abs(zero - y(value))} rx={3} fill={color} /> : null;

  return <View onLayout={({ nativeEvent }) => setWidth(nativeEvent.layout.width)}>
    {compare ? <View style={styles.legend}>{[{ label: 'Budget', color: budget }, { label: 'Spent', color: spent }].map(entry =>
      <View key={entry.label} style={styles.legendEntry}><View style={[styles.swatch, { backgroundColor: entry.color }]} />
        <Text style={[typography.caption, { color: colors.muted }]}>{entry.label}</Text></View>)}</View> : null}
    <View style={styles.axes}>
      <View style={{ width: axis }} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
        {ticks.map(({ value, label }) => <Text key={value} numberOfLines={1} adjustsFontSizeToFit
          style={[typography.caption, styles.tick, { color: colors.muted, top: y(value) - inset / 2, height: inset }]}>{label}</Text>)}
      </View>
      <ScrollView horizontal scrollEnabled={plot > available} style={styles.viewport}
        accessibilityLabel="Spending chart. Exact values are in Budget details.">
        <View style={{ width: plot, height: height + inset * 2 + 26 * fontScale }}
          accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
          <Svg width={plot} height={height + inset * 2}>
            {ticks.map(({ value }) => <Line key={value} x1={0} x2={plot} y1={y(value)} y2={y(value)}
              stroke={value === 0 ? colors.border : colors.softBorder} strokeDasharray={value === 0 ? undefined : '4 4'} />)}
            {mode === 'trend' && rows.length > 1 ? <>
              <Defs><LinearGradient id="historyArea" x1="0%" x2="0%" y1="0%" y2="100%">
                <Stop offset="0" stopColor={spent} stopOpacity={0.24} /><Stop offset="1" stopColor={spent} stopOpacity={0.02} />
              </LinearGradient></Defs>
              <Polygon points={x(0) + ',' + zero + ' ' + line + ' ' + x(rows.length - 1) + ',' + zero} fill="url(#historyArea)" />
              <Polyline points={line} fill="none" stroke={spent} strokeWidth={2} strokeLinejoin="round" />
            </> : null}
            {rows.map((row, i) => mode === 'trend'
              ? <Circle key={row.month} cx={x(i)} cy={y(row.spent)} r={4} fill={spent} stroke={colors.surface} strokeWidth={1} />
              : <G key={row.month}>
                {compare ? bar(row.budgeted, x(i) - (barWidth + 3) / 2, budget) : null}
                {bar(row.spent, x(i) + (compare ? (barWidth + 3) / 2 : 0), spent)}
              </G>)}
          </Svg>
          {rows.map((row, i) => <View key={row.month} pointerEvents="none" style={[styles.labels, { left: i * step, width: step, height: height + inset * 2 }]}>
            <Text style={[typography.caption, styles.value, { top: y(row.spent) - inset, height: inset, color: colors.text }]}
              numberOfLines={1} adjustsFontSizeToFit minimumFontScale={0.65}>{formatCurrency(row.spent)}</Text>
            <Text style={[typography.caption, styles.month, { color: colors.muted }]} numberOfLines={1}>{sameYear ? monthOnly.format(new Date(row.month + '-01T12:00:00Z')) : formatMonth(row.month + '-01T12:00:00Z')}
            </Text>
          </View>)}
        </View>
      </ScrollView>
    </View>
  </View>;
}

const styles = StyleSheet.create({
  axes: { flexDirection: 'row' },
  viewport: { flex: 1 },
  tick: { position: 'absolute', left: 0, right: spacing.xs, textAlign: 'right', textAlignVertical: 'center' },
  labels: { position: 'absolute', top: 0 },
  value: { position: 'absolute', left: 0, right: 0, textAlign: 'center', fontWeight: '700', textAlignVertical: 'center' },
  month: { position: 'absolute', top: '100%', left: 0, right: 0, textAlign: 'center' },
  legend: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  legendEntry: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  swatch: { width: 8, height: 8, borderRadius: 2 },
});
