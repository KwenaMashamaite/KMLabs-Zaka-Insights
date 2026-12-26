import { Icon } from 'kmlabs.components.reactnative';
import { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import Svg, { Circle, Line, Polyline } from 'react-native-svg';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { chartScale } from '../../../shared/charts/chartScale';
import { formatChartTick } from '../../../shared/charts/chartFormatting';
import { ChartValuesDisclosure } from '../../../shared/charts/ChartValuesDisclosure';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { Panel } from '../../../shared/components/Panel';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { BudgetReportHistoryRow } from '../models/BudgetReportHistoryRow';
import { reportHistoryKey } from '../viewmodels/mergeReportHistory';
import { historyInsight, historyRange, reportHistoryLabels, reportMoney, reportMonth, reportToday, reportUsage } from '../viewmodels/reportPresentation';

export function ReportHistoryGraph({ rows }: { rows: BudgetReportHistoryRow[] }) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  const [range, setRange] = useWorkspacePosition<number>('reportHistoryRange', 0);
  const [choosing, setChoosing] = useState(false);
  const [expanded, setExpanded] = useState(false);
  const entries = reportHistoryLabels(historyRange(rows, range || undefined));
  const first = entries[0], latest = entries.at(-1);
  if (!first || !latest) return null;
  const firstLabel = reportMonth(first.row.month);
  const lastLabel = reportMonth(latest.row.month);
  const rangeLabel = firstLabel === lastLabel ? firstLabel : firstLabel + ' – ' + lastLabel;
  const today = reportToday();

  return <Panel style={styles.stack}>
    <View style={styles.row}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text, flexShrink: 1 }]}>Actual vs plan</Text>
      <Pressable accessibilityRole="button" accessibilityLabel={'Choose graph range, ' + rangeLabel} accessibilityState={{ expanded: choosing }}
        onPress={() => { interact(); setChoosing(true); }} style={styles.range}>
        <Text style={[typography.compactLabel, { color: colors.informationText, flexShrink: 1, textAlign: 'right' }]}>{rangeLabel}</Text>
        <Icon name="chevronDown" color={colors.informationText} size={16} />
      </Pressable>
    </View>
    <View style={styles.legend}>
      {[{ label: 'Target', color: colors.informationText }, { label: 'Spent', color: colors.feedback.success.foreground }].map(entry =>
        <View key={entry.label} style={styles.legendEntry}><View style={[styles.swatch, { backgroundColor: entry.color }]} />
          <Text style={[typography.caption, { color: colors.muted }]}>{entry.label}</Text></View>)}
    </View>
    <ReportHistoryPlot entries={entries} />
    <View style={styles.row}><Icon name="info" color={colors.informationText} size={18} />
      <Text style={[typography.caption, { color: colors.muted, flex: 1 }]}>{historyInsight(latest.row, latest.full, today)}</Text></View>
    <ChartValuesDisclosure title="Period values" expanded={expanded} onToggle={() => setExpanded(value => !value)}>
      <View style={styles.tableRow}>
        {['Period', 'Target', 'Spent', 'Used'].map((label, index) => <Text key={label} style={[typography.caption, index === 0 ? styles.period : index === 3 ? styles.usage : styles.amount, { color: colors.muted }]}>{label}</Text>)}
      </View>
      {[...entries].reverse().map(({ row, short, full }) => <View key={reportHistoryKey(row)} style={[styles.tableRow, { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }]}>
        <Text accessibilityLabel={full} style={[typography.compactLabel, styles.period, { color: colors.informationText }]}>{short}</Text>
        <Text style={[typography.caption, styles.amount, { color: colors.text }]}>{reportMoney(row.target)}</Text>
        <Text style={[typography.caption, styles.amount, { color: colors.text }]}>{reportMoney(row.spent)}</Text>
        <Text style={[typography.caption, styles.usage, { color: colors.text }]}>{reportUsage(row.target, row.usagePercent)}</Text>
      </View>)}
    </ChartValuesDisclosure>
    {choosing ? <BottomSheet visible title="Choose graph range" onClose={() => setChoosing(false)}>
      {[{ value: 0, label: 'All loaded periods' }, { value: 6, label: 'Last six months' }, { value: 12, label: 'Last twelve months' }].map(choice =>
        <SelectablePanel key={choice.value} label={choice.label} selected={range === choice.value}
          onPress={() => { setRange(choice.value); setChoosing(false); }} />)}
    </BottomSheet> : null}
  </Panel>;
}

/** Plot real chronological periods on separate slots, even when two share a month. */
function ReportHistoryPlot({ entries }: { entries: ReturnType<typeof reportHistoryLabels> }) {
  const { colors } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const [width, setWidth] = useState(0);
  const scale = chartScale(entries.flatMap(({ row }) => [row.target, row.spent]));
  const axis = Math.min(90, Math.max(40, ...scale.ticks.map(value => formatChartTick(value, reportMoney).length * 6 * fontScale)));
  const viewport = Math.max(1, (width || 280) - axis);
  const plot = Math.max(viewport, entries.length * 35 * fontScale);
  const step = plot / entries.length;
  const height = Math.max(150, 120 * fontScale);
  const inset = 14 * Math.max(1, fontScale);
  const x = (index: number) => (index + 0.5) * step;
  const y = (amount: number) => inset + scale.fraction(amount) * height;
  const points = (field: 'target' | 'spent') => entries.map(({ row }, index) => x(index) + ',' + y(row[field])).join(' ');
  const target = colors.informationText, spent = colors.feedback.success.foreground;
  return <View onLayout={({ nativeEvent }) => setWidth(nativeEvent.layout.width)} style={{ flexDirection: 'row' }}>
    <View style={{ width: axis }} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
      {scale.ticks.map(value => <Text key={value} numberOfLines={1} adjustsFontSizeToFit style={[typography.caption, styles.axis,
        { color: colors.muted, top: y(value) - inset / 2, height: inset }]}>{formatChartTick(value, reportMoney)}</Text>)}
    </View>
    <ScrollView horizontal scrollEnabled={plot > viewport} style={{ flex: 1 }} accessibilityLabel="Actual versus plan graph. Exact amounts are in Period values.">
      <View style={{ width: plot, height: height + 2 * inset + 25 * fontScale }} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
        <Svg width={plot} height={height + 2 * inset}>
          {scale.ticks.map(value => <Line key={value} x1={0} x2={plot} y1={y(value)} y2={y(value)} stroke={colors.softBorder} strokeDasharray="4 4" />)}
          <Polyline points={points('target')} fill="none" stroke={target} strokeWidth={2.3} strokeDasharray="6 4" strokeLinejoin="round" />
          <Polyline points={points('spent')} fill="none" stroke={spent} strokeWidth={2.3} strokeLinejoin="round" />
          {entries.map(({ row }, index) => <Circle key={reportHistoryKey(row) + ':target'} cx={x(index)} cy={y(row.target)} r={4} fill={target} stroke={colors.surface} strokeWidth={1} />)}
          {entries.map(({ row }, index) => <Circle key={reportHistoryKey(row) + ':spent'} cx={x(index)} cy={y(row.spent)} r={4} fill={spent} stroke={colors.surface} strokeWidth={1} />)}
        </Svg>
        <View style={{ flexDirection: 'row' }}>{entries.map(({ row, short }) => <Text key={reportHistoryKey(row)} numberOfLines={1} adjustsFontSizeToFit
          style={[typography.caption, { width: step, textAlign: 'center', color: colors.muted }]}>{short}</Text>)}</View>
      </View>
    </ScrollView>
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  row: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  range: { flexShrink: 1, flexDirection: 'row', alignItems: 'center', gap: spacing.xs, minHeight: 44 },
  legend: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  legendEntry: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  swatch: { width: 9, height: 9, borderRadius: 5 },
  axis: { position: 'absolute', left: 0, right: spacing.xs, textAlign: 'right' },
  tableRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, paddingVertical: spacing.sm },
  period: { flex: 0.95, minWidth: 0 },
  amount: { flex: 1.25, minWidth: 0, textAlign: 'right', fontVariant: ['tabular-nums'] },
  usage: { flex: 0.85, minWidth: 0, textAlign: 'right', fontVariant: ['tabular-nums'] },
});
