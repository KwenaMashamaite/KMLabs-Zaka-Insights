import { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { formatChartTick } from '../../../shared/charts/chartFormatting';
import { datePosition } from '../../../shared/charts/chartScale';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import type { CreditUtilization } from '../models/CreditUtilization';
import { creditDateLabel, peakCreditPeriod } from '../viewmodels/creditPeriods';
import { creditUsage, latestCombinedCreditSnapshot } from '../viewmodels/creditUtilization';
import { CombinedCreditPlot } from './CombinedCreditPlot';

const zar = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
const percent = new Intl.NumberFormat('en-ZA', { style: 'percent', maximumFractionDigits: 1 });
const percentLabel = (value: number) => percent.format(value / 100);

export function CombinedCreditHistory({ value }: { value: CreditUtilization }) {
  const { colors, themeMode } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const [expanded, setExpanded] = useState(false);
  const rows = [...value.points].filter((point) => datePosition(point.date, 'day') !== undefined)
    .sort((a, b) => a.date.localeCompare(b.date))
    .map((point) => ({ date: point.date, usage: creditUsage(point.utilizedAmount, point.creditLimit), used: point.utilizedAmount }));
  const latest = latestCombinedCreditSnapshot(value);
  const peak = peakCreditPeriod(value);
  const usageColor = themeMode === 'dark' ? '#b6acd6' : '#655486';
  const sectionStyle = [styles.section, { borderTopColor: colors.softBorder }];
  const cell = (index: number) => ({ minWidth: [91, 84, 106][index] * Math.max(1, fontScale), flexGrow: 1 });

  return (
    <View style={styles.stack}>
      <Panel style={[styles.card, { borderColor: colors.feedback.info.border }]}>
        <View style={styles.spread}>
          <Text style={[typography.body, { color: colors.muted }]}>Latest utilisation</Text>
          {latest ? <Text style={[typography.caption, { color: colors.informationText }]}>{creditDateLabel(latest.date)}</Text> : null}
        </View>
        {latest ? <>
          <View style={styles.spread}>
            <View style={styles.peakGroup}>
              <Text style={[typography.display, { color: colors.text }]}>{percentLabel(latest.percent)}</Text>
              {peak !== undefined ? <View style={[styles.pill, { backgroundColor: colors.informationSurface }]}>
                <Text style={[typography.compactLabel, { color: colors.informationText }]}>
                  {Math.abs(peak - latest.percent) < 0.000001 ? 'Period peak' : 'Period peak · ' + percentLabel(peak)}
                </Text>
              </View> : null}
            </View>
            <AppArtwork name="creditCard" size={40} />
          </View>
          <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
            style={[styles.track, { backgroundColor: colors.offset }]}>
            <View style={[styles.fill, { width: `${latest.progress}%`, backgroundColor: colors.informationText }]} />
          </View>
          <View style={styles.spread}>
            <Text style={[typography.compactLabel, styles.numeric, { color: colors.text }]}>{zar.format(latest.used)} used</Text>
            <Text style={[typography.body, styles.numeric, { color: colors.muted }]}>{zar.format(latest.limit)} limit</Text>
          </View>
        </> : <Text style={[typography.body, { color: colors.muted }]}>No current utilisation available</Text>}
      </Panel>
      {rows.length ? <Panel style={styles.card}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Utilisation history</Text>
        <CombinedCreditPlot kind="bar" rows={rows.map(({ date, usage }) => ({ date, value: usage }))}
          color={usageColor} formatValue={percentLabel} formatTick={percentLabel} />
        <View style={sectionStyle}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Balance used</Text>
          <CombinedCreditPlot kind="line" rows={rows.map(({ date, used }) => ({ date, value: used }))}
            color={colors.informationText} formatValue={zar.format} formatTick={(amount) => formatChartTick(amount, zar.format)} />
        </View>
        <View style={sectionStyle}>
          <Pressable accessibilityRole="button" accessibilityState={{ expanded }} onPress={() => setExpanded(!expanded)}
            style={({ pressed }) => [styles.disclosure, pressed && styles.pressed]}>
            <AppArtwork name="calendar" size={22} />
            <Text style={[typography.contentHeading, styles.disclosureLabel, { color: colors.text }]}>Monthly values</Text>
            <View style={expanded && styles.flipped}>
              <ControlIcon name="chevron-down" size={18} color={colors.informationText} />
            </View>
          </Pressable>
          {expanded ? <ScrollView horizontal nestedScrollEnabled directionalLockEnabled accessibilityLabel="Credit monthly values"
            contentContainerStyle={styles.tableContainer}>
            <View style={styles.tableContainer}>
              <View style={styles.tableRow}>
                {['Date', 'Utilisation', 'Balance used'].map((title, index) =>
                  <Text key={title} accessibilityRole="header"
                    style={[typography.caption, cell(index), index > 0 && styles.end, { color: colors.muted }]}>{title}</Text>)}
              </View>
              {[...rows].reverse().map((row) => (
                <View key={row.date} style={[styles.tableRow, styles.tableDivider, { borderColor: colors.softBorder }]}>
                  <Text style={[typography.caption, cell(0), { color: colors.text }]}>{creditDateLabel(row.date)}</Text>
                  <Text style={[typography.compactLabel, cell(1), styles.end, styles.numeric, { color: usageColor }]}>
                    {row.usage === undefined ? '—' : percentLabel(row.usage)}
                  </Text>
                  <Text style={[typography.compactLabel, cell(2), styles.end, styles.numeric, { color: colors.text }]}>
                    {Number.isFinite(row.used) ? zar.format(row.used) : '—'}
                  </Text>
                </View>
              ))}
            </View>
          </ScrollView> : null}
        </View>
      </Panel> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  card: { gap: spacing.md, padding: spacing.md },
  spread: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: spacing.sm },
  peakGroup: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  pill: { borderRadius: radius.sm, paddingHorizontal: spacing.sm, paddingVertical: spacing.xs },
  track: { height: 7, borderRadius: radius.sm, overflow: 'hidden' },
  fill: { height: '100%', borderRadius: radius.sm },
  numeric: { fontVariant: ['tabular-nums'] },
  section: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.md, gap: spacing.sm },
  disclosure: { flexDirection: 'row', alignItems: 'center', minHeight: 44, gap: spacing.sm },
  disclosureLabel: { flex: 1, minWidth: 0 },
  pressed: { opacity: 0.8 },
  flipped: { transform: [{ rotate: '180deg' }] },
  tableContainer: { flexGrow: 1 },
  tableRow: { flexDirection: 'row', alignItems: 'center', paddingVertical: spacing.sm, gap: spacing.xs },
  tableDivider: { borderTopWidth: StyleSheet.hairlineWidth },
  end: { textAlign: 'right' },
});
