import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ChartLegend } from '../../../../shared/charts/ChartLegend';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { SalaryHistoryMetric } from '../../models/SalaryHistoryMetric';
import type { SalaryHistoryPoint } from '../../models/SalaryHistoryPoint';
import { salaryIncreasePresentation } from '../../viewmodels/salaryIncreasePresentation';
import { formatCurrency, formatSalaryMonth } from '../../viewmodels/salaryPayslipList';
import { SalaryGroupedPlot } from './SalaryHistoryPlot';

interface SalaryIncreaseComparisonProps {
  earlier: SalaryHistoryPoint;
  later: SalaryHistoryPoint;
  metric: SalaryHistoryMetric;
}

export function SalaryIncreaseComparison({ earlier, later, metric }: SalaryIncreaseComparisonProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const [showMetrics, setShowMetrics] = useState(false);
  const [active, setActive] = useState<SalaryHistoryMetric | null>(null);
  const { metrics, headline } = salaryIncreasePresentation(earlier, later, metric);
  const dates = [formatSalaryMonth(earlier.month), formatSalaryMonth(later.month)];
  const series = [
    { label: dates[0], color: colors.muted },
    { label: dates[1], color: colors.informationText },
  ];
  const headlineTone = headline.tone === 'neutral' ? undefined : colors.feedback[headline.tone];
  const titleLabel = headline.id === 'ctc' ? 'cost to company' : headline.label.toLowerCase();
  const headlineTitle = headline.trend === 'unchanged' ? `No change in ${titleLabel}`
    : `${headline.trend === 'increase' ? 'Increase' : 'Decrease'} in ${titleLabel}`;

  return (
    <View style={styles.stack}>
      <Panel style={styles.summary}>
        <View style={styles.copy}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.informationText }]}>{headlineTitle}</Text>
          <View style={styles.summaryFigures}>
            <Text style={[typography.display, styles.number, styles.shrink, { color: colors.text }]}>{headline.amount}</Text>
            {headline.percentage ? (
              <Text style={[typography.captionPill, styles.pill, { color: headlineTone?.foreground ?? colors.muted,
                backgroundColor: headlineTone?.surface ?? colors.surfaceRaised }]}>{headline.percentage}</Text>
            ) : <Text style={[typography.caption, styles.shrink, { color: colors.muted }]}>Percentage unavailable</Text>}
          </View>
          <Text style={[typography.body, { color: colors.muted }]}>
            From {formatCurrency(headline.before)} to {formatCurrency(headline.after)}
          </Text>
        </View>
        <AppArtwork name={headline.id === 'deductions' ? 'receipt' : 'wallet'} size={50} />
      </Panel>

      <Panel style={styles.stack}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Pay comparison</Text>
        <SalaryGroupedPlot series={series} points={metrics.map(({ id, chartLabel, before, after }) => ({
          key: id, label: chartLabel, values: [before, after],
        }))} />
        <ChartLegend entries={series} />
        <View style={[styles.section, { borderColor: colors.softBorder }]}>
          <Pressable accessibilityRole="button" accessibilityLabel="Change by metric" accessibilityState={{ expanded: showMetrics }}
            onPress={() => { recordInteraction(); setShowMetrics(!showMetrics); if (showMetrics) setActive(null); }}
            style={({ pressed }) => [styles.heading, pressed && styles.pressed]}>
            <AppArtwork name="chart" size={22} />
            <Text style={[typography.contentHeading, styles.label, { color: colors.text }]}>Change by metric</Text>
            <Disclosure expanded={showMetrics} color={colors.informationText} />
          </Pressable>

          {showMetrics ? metrics.map((row) => {
            const expanded = active === row.id;
            const percentColor = row.tone === 'neutral' ? colors.muted : colors.feedback[row.tone].foreground;
            const percentLabel = row.percentage ?? 'Percentage unavailable';
            return (
              <View key={row.id} style={[styles.section, { borderColor: colors.softBorder }]}>
                <Pressable accessibilityRole="button" accessibilityState={{ expanded }}
                  accessibilityLabel={`${row.label}, ${row.amount}, ${percentLabel}`}
                  onPress={() => { recordInteraction(); setActive(expanded ? null : row.id); }}
                  style={({ pressed }) => [styles.metricRow, pressed && styles.pressed]}>
                  <Text style={[typography.body, styles.label, { color: expanded ? colors.informationText : colors.text }]}>{row.label}</Text>
                  <View style={styles.changes}>
                    <Text style={[typography.compactLabel, styles.figure, { color: colors.text }]}>{row.amount}</Text>
                    <Text style={[typography.captionPill, styles.figure, { color: percentColor }]}>{row.percentage ?? '—'}</Text>
                  </View>
                  <Disclosure expanded={expanded} color={expanded ? colors.informationText : colors.muted} />
                </Pressable>
                {expanded ? (
                  <View style={[styles.comparison, { backgroundColor: colors.surfaceRaised }]}>
                    {[row.before, row.after].map((value, index) => (
                      <View key={dates[index]} style={[styles.comparisonValue, index === 1 && { borderLeftWidth: StyleSheet.hairlineWidth, borderColor: colors.border }]}>
                        <Text style={[typography.caption, styles.center, { color: colors.muted }]}>{dates[index]}</Text>
                        <Text style={[typography.compactLabel, styles.number, styles.center, { color: colors.text }]}>{formatCurrency(value)}</Text>
                      </View>
                    ))}
                  </View>
                ) : null}
              </View>
            );
          }) : null}
        </View>
      </Panel>
    </View>
  );
}

function Disclosure({ expanded, color }: { expanded: boolean; color: string }) {
  return (
    <View style={expanded ? styles.flipped : undefined}>
      <ControlIcon name="chevron-down" size={17} color={color} />
    </View>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  summary: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', columnGap: spacing.md, rowGap: spacing.xs },
  summaryFigures: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  copy: { flexGrow: 1, flexShrink: 1, flexBasis: '67%', minWidth: 0, gap: spacing.xs },
  shrink: { flexShrink: 1 },
  number: { fontVariant: ['tabular-nums'] },
  pill: { flexShrink: 1, borderRadius: radius.sm, paddingHorizontal: spacing.sm, paddingVertical: spacing.xs },
  section: { borderTopWidth: StyleSheet.hairlineWidth },
  heading: { flexDirection: 'row', alignItems: 'center', minHeight: 48, gap: spacing.sm },
  label: { flex: 1, minWidth: 0 },
  pressed: { opacity: 0.8 },
  metricRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, minHeight: 48, paddingVertical: spacing.sm },
  changes: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'flex-end', alignItems: 'center',
    columnGap: spacing.sm, rowGap: spacing.xs, maxWidth: '56%', minWidth: 0 },
  figure: { flexShrink: 1, textAlign: 'right', fontVariant: ['tabular-nums'] },
  flipped: { transform: [{ rotate: '180deg' }] },
  comparison: { flexDirection: 'row', borderRadius: radius.md, marginBottom: spacing.sm, paddingVertical: spacing.md },
  comparisonValue: { flex: 1, minWidth: 0, paddingHorizontal: spacing.xs, gap: spacing.xs },
  center: { textAlign: 'center' },
});
