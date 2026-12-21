import { Icon } from 'kmlabs.components.reactnative';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import Svg, { Path } from 'react-native-svg';
import { ChartLegend } from '../../../../shared/charts/ChartLegend';
import { ChartValuesDisclosure } from '../../../../shared/charts/ChartValuesDisclosure';
import { Panel } from '../../../../shared/components/Panel';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { LedgerGraphKind } from '../../models/LedgerGraphKind';
import type { LedgerGraphPoint } from '../../viewmodels/ledgerGraphSeries';
import { formatMoney } from '../../viewmodels/transactionFormatting';
import { featuredGraphPoint, signedSummaryMoney } from '../../viewmodels/transactionSummaryPresentation';
import { LedgerTrendPlot } from './LedgerTrendPlot';

type TrendKind = Exclude<LedgerGraphKind, 'income' | 'spending' | 'fees'>;
type GraphDisplay = 'line' | 'bar';

const fullMonth = new Intl.DateTimeFormat('en-ZA', { month: 'long', timeZone: 'UTC' });
const shortMonth = new Intl.DateTimeFormat('en-ZA', { month: 'short', timeZone: 'UTC' });
const monthWithYear = new Intl.DateTimeFormat('en-ZA', { month: 'short', year: 'numeric', timeZone: 'UTC' });
const shortDay = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', timeZone: 'UTC' });
const dayWithYear = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });
const countLabel = new Intl.NumberFormat('en-ZA');
const seriesDetails = {
  cash: { title: 'Net movement', columns: ['Money in', 'Money out'], note: 'Money in and money out exclude fees.' },
  net: { title: 'Net movement', columns: ['Net movement'], note: 'Money in minus money out each month. Fees are shown separately in Summary.' },
  daily: { title: 'Highest spend', columns: ['Daily spend'], note: 'Daily spend includes money out and fees.' },
  balance: { title: 'Combined balance', columns: ['Comparable balance'], note: 'We add the latest balances for the same accounts each month. Months with missing balances are skipped.' },
  volume: { title: 'Transactions', columns: ['Transactions'], note: 'Each part of a split counts once. Matched internal transfers are excluded.' },
  average: { title: 'Average value', columns: ['Average value'], note: 'We divide the total money in, money out and fees by the number of transactions each month.' },
} satisfies Record<TrendKind, { title: string; columns: string[]; note: string }>;

export function LedgerGraph({ kind, points, display, onDisplay }: {
  kind: TrendKind;
  points: LedgerGraphPoint[];
  display: GraphDisplay;
  onDisplay: (display: GraphDisplay) => void;
}) {
  const { colors, themeMode } = useAppTheme();
  const interact = useSessionInteraction();
  const [expanded, setExpanded] = useState(false);
  const isDaily = kind === 'daily';
  const allowsLine = kind === 'net' || isDaily || kind === 'balance';
  const details = seriesDetails[kind];
  const featured = featuredGraphPoint(kind, points);
  if (!featured) return null;
  const date = (key: string) => new Date(key + (isDaily ? 'T12:00:00Z' : '-01T12:00:00Z'));
  const multiYear = points[0].label.slice(0, 4) !== points.at(-1)?.label.slice(0, 4);
  const dailySingleMonth = isDaily && points.length <= 8 && points[0].label.slice(0, 7) === points.at(-1)?.label.slice(0, 7);
  const formatValue = kind === 'volume' ? (value: number) => countLabel.format(value) : kind === 'net' ? signedSummaryMoney : formatMoney;
  const headline = kind === 'cash' ? signedSummaryMoney(featured.values[0] - featured.values[1]) : formatValue(featured.values[0]);
  const longLabel = (key: string) => (isDaily ? dayWithYear : monthWithYear).format(date(key));
  const axisLabel = (key: string) => isDaily ? dailySingleMonth ? String(Number(key.slice(8, 10)))
    : (multiYear ? dayWithYear : shortDay).format(date(key)) : (multiYear ? monthWithYear : shortMonth).format(date(key));
  const secondary = themeMode === 'dark' ? '#b0afe8' : '#55538f';
  const gain = themeMode === 'dark' ? colors.feedback.success.foreground : colors.positive;
  const palette = kind === 'cash' ? [gain, colors.informationText] : [
    kind === 'volume' || kind === 'balance' ? secondary : isDaily ? colors.informationText : gain,
  ];

  return (
    <Panel style={styles.stack}>
      {allowsLine ? <View accessibilityRole="tablist" accessibilityLabel="Chart view"
        style={[styles.switcher, { backgroundColor: colors.surface, borderColor: colors.softBorder }]}>
        {(['line', 'bar'] as const).map((mode) => {
          const active = mode === display;
          const color = active ? colors.informationText : colors.muted;
          const label = mode === 'line' ? 'Line' : 'Bars';
          return <Pressable key={mode} accessibilityRole="tab" accessibilityLabel={label} accessibilityState={{ selected: active }}
            onPress={() => { interact(); onDisplay(mode); }}
            style={({ pressed }) => [styles.switchOption, active && { backgroundColor: colors.informationSurface, borderColor: colors.feedback.info.border },
              pressed && styles.pressed]}>
            {mode === 'line' ? <Svg width={18} height={18} viewBox="0 0 24 24" accessible={false}>
              <Path d="m3 18 6-8 5 4 7-9" stroke={color} strokeWidth={1.7} strokeLinecap="round" strokeLinejoin="round" fill="none" />
            </Svg> : <Icon name="barChart" color={color} size={18} />}
            <Text style={[typography.segment, styles.optionText, { color: active ? colors.text : colors.muted }]}>{label}</Text>
          </Pressable>;
        })}
      </View> : null}
      <View style={styles.headline}>
        <Text style={[typography.body, { color: colors.muted }]}>{details.title} · {(isDaily ? shortDay : multiYear ? monthWithYear : fullMonth).format(date(featured.label))}</Text>
        <Text accessibilityRole="header" style={[styles.amount, { color: colors.text }]}>{headline}</Text>
      </View>
      {kind === 'cash' ? <ChartLegend entries={details.columns.map((label, index) => ({ label, color: palette[index] }))} /> : null}
      <LedgerTrendPlot points={points} palette={palette} formatTick={kind === 'volume' ? formatValue : formatMoney}
        pointLabel={axisLabel} highlighted={featured.label} integer={kind === 'volume'} interval={isDaily ? 'day' : 'month'}
        line={allowsLine && display === 'line'} signed={kind === 'net'} />
      <View style={[styles.note, { borderColor: colors.softBorder }]}>
        <Icon name="info" size={17} color={colors.informationText} />
        <Text style={[typography.caption, styles.noteText, { color: colors.muted }]}>{details.note}</Text>
      </View>
      <ChartValuesDisclosure title="Chart values" expanded={expanded} onToggle={() => setExpanded((value) => !value)}>
        <View style={[styles.tableRow, { borderColor: colors.softBorder }]}>
          <Text style={[typography.caption, styles.date, { color: colors.muted }]}>{isDaily ? 'Date' : 'Month'}</Text>
          {details.columns.map((column) => <Text key={column} style={[typography.caption, styles.cell, { color: colors.muted }]}>{column}</Text>)}
        </View>
        {expanded ? points.map(({ label, values }) => <View key={label} style={[styles.tableRow, { borderColor: colors.softBorder }]}>
          <Text style={[typography.body, styles.date, { color: colors.text }]}>{longLabel(label)}</Text>
          {details.columns.map((column, index) => <Text key={column}
            accessibilityLabel={`${longLabel(label)}, ${column}: ${formatValue(values[index])}`}
            style={[typography.compactLabel, styles.cell, { color: colors.text }]}>{formatValue(values[index])}</Text>)}
        </View>) : null}
      </ChartValuesDisclosure>
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.lg },
  switcher: { flexDirection: 'row', borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md, padding: spacing.xs, gap: spacing.xs },
  switchOption: { flex: 1, minWidth: 0, alignItems: 'center', justifyContent: 'center', flexDirection: 'row', flexWrap: 'wrap',
    minHeight: 44, padding: spacing.xs, gap: spacing.xs, borderRadius: radius.sm, borderWidth: StyleSheet.hairlineWidth, borderColor: 'transparent' },
  optionText: { flexShrink: 1, textAlign: 'center' },
  pressed: { opacity: 0.78 },
  headline: { gap: spacing.xs },
  amount: { ...typography.display, fontVariant: ['tabular-nums'] },
  note: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm, paddingTop: spacing.md, borderTopWidth: StyleSheet.hairlineWidth },
  noteText: { flex: 1, minWidth: 0 },
  tableRow: { flexDirection: 'row', alignItems: 'baseline', borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm, gap: spacing.xs },
  date: { flex: 1, minWidth: 0 },
  cell: { flex: 1, minWidth: 0, textAlign: 'right', fontVariant: ['tabular-nums'] },
});
