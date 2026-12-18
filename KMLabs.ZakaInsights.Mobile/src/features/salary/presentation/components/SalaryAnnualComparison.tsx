import { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { ChartLegend } from '../../../../shared/charts/ChartLegend';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { annualMetrics } from '../../viewmodels/salaryAnnualPresentation';
import type { AnnualSalaryRow } from '../../viewmodels/salaryPayslipDetails';
import { formatCurrency } from '../../viewmodels/salaryPayslipList';
import { SalaryGroupedPlot } from './SalaryHistoryPlot';

interface SalaryAnnualComparisonProps {
  rows: readonly AnnualSalaryRow[];
  metrics: ReadonlyArray<(typeof annualMetrics)[number]>;
}

export function SalaryAnnualComparison({ rows, metrics }: SalaryAnnualComparisonProps) {
  const { colors, themeMode } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const recordInteraction = useSessionInteraction();
  const [expanded, setExpanded] = useState(false);
  const [viewport, setViewport] = useState(0);
  const latestYear = rows.at(-1)?.year;
  const colorsByMetric = {
    ctc: colors.muted,
    bonus: themeMode === 'light' ? '#326984' : '#8bb6d3',
    gross: colors.feedback.success.border,
    deductions: colors.feedback.error.border,
    nett: colors.informationText,
  };
  const series = metrics.map((metric) => ({ ...metric, color: colorsByMetric[metric.id] }));
  const labelWidth = Math.max(86, 86 * fontScale);
  const valueWidth = Math.max(80 * fontScale, (viewport - labelWidth) / Math.max(1, rows.length));
  const tableWidth = labelWidth + valueWidth * rows.length;
  const yearText = (row: AnnualSalaryRow) => `${row.year}, ${row.months} of 12 months covered`;
  if (!rows.length) return null;

  return (
    <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>All years</Text>
      <View accessible accessibilityLabel={`Annual salary comparison. ${rows.map(yearText).join('. ')}. Expand Annual values for amounts.`}>
        <SalaryGroupedPlot series={series} points={rows.map((row) => ({
          key: row.year, label: row.year, caption: `${row.months} ${row.months === 1 ? 'month' : 'months'}`,
          emphasised: row.months < 12, values: series.map(({ id }) => row[id]),
        }))} />
      </View>
      <ChartLegend entries={series} />
      <View style={[styles.section, { borderColor: colors.softBorder }]}>
        <Pressable accessibilityRole="button" accessibilityState={{ expanded }} accessibilityLabel="Annual values"
          onPress={() => { recordInteraction(); setExpanded((value) => !value); }}
          style={({ pressed }) => [styles.heading, pressed && styles.pressed]}>
          <AppArtwork name="calendar" size={22} />
          <Text style={[typography.contentHeading, styles.label, { color: colors.text }]}>Annual values</Text>
          <View style={expanded ? styles.flipped : undefined}>
            <ControlIcon name="chevron-down" size={17} color={colors.informationText} />
          </View>
        </Pressable>
        {expanded ? (
          <View onLayout={({ nativeEvent }) => setViewport(nativeEvent.layout.width)}>
            <ScrollView horizontal nestedScrollEnabled directionalLockEnabled
              scrollEnabled={viewport > 0 && tableWidth > viewport + 1}
              showsHorizontalScrollIndicator={viewport > 0 && tableWidth > viewport + 1}>
              <View style={{ width: tableWidth }}>
                <View style={[styles.row, styles.tableHeader, { backgroundColor: colors.surfaceRaised }]}>
                  <Text style={[typography.caption, styles.cell, { width: labelWidth, color: colors.muted }]}>Metric</Text>
                  {rows.map((row) => (
                    <Text key={row.year} accessibilityLabel={yearText(row)} style={[typography.compactLabel, styles.cell,
                      styles.value, { width: valueWidth, color: row.year === latestYear ? colors.informationText : colors.text }]}>
                      {row.year}
                    </Text>
                  ))}
                </View>
                {series.map(({ id, label, color }, index) => (
                  <View key={id} style={[styles.row, index > 0 && styles.section, { borderColor: colors.softBorder }]}>
                    <View style={[styles.cell, styles.metric, { width: labelWidth }]}>
                      <View style={[styles.swatch, { backgroundColor: color }]} />
                      <Text style={[typography.caption, styles.label, { color: colors.text }]}>{label}</Text>
                    </View>
                    {rows.map((row) => {
                      const amount = formatCurrency(row[id]);
                      return (
                        <Text key={row.year} accessibilityLabel={`${label}, ${row.year}, ${amount}`}
                          style={[row.year === latestYear ? typography.captionPill : typography.caption,
                            styles.cell, styles.value, { width: valueWidth, color: colors.text }]}>
                          {amount}
                        </Text>
                      );
                    })}
                  </View>
                ))}
              </View>
            </ScrollView>
          </View>
        ) : null}
      </View>
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  section: { borderTopWidth: StyleSheet.hairlineWidth },
  heading: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 48 },
  label: { flex: 1, minWidth: 0 },
  pressed: { opacity: 0.8 },
  flipped: { transform: [{ rotate: '180deg' }] },
  row: { flexDirection: 'row', alignItems: 'center', minHeight: 44 },
  tableHeader: { borderRadius: radius.sm },
  cell: { paddingHorizontal: spacing.xs, paddingVertical: spacing.sm },
  metric: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  swatch: { width: 8, height: 8, borderRadius: 2 },
  value: { textAlign: 'right', fontVariant: ['tabular-nums'] },
});
