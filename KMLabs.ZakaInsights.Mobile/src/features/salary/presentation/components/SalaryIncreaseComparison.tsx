import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { SalaryHistoryMetric } from '../../models/SalaryHistoryMetric';
import type { SalaryHistoryPoint } from '../../models/SalaryHistoryPoint';
import { salaryHistoryMetrics, salaryIncreaseDelta } from '../../viewmodels/salaryHistorySeries';
import { formatCurrency, formatSalaryMonth } from '../../viewmodels/salaryPayslipList';

interface SalaryIncreaseComparisonProps {
  earlier: SalaryHistoryPoint;
  later: SalaryHistoryPoint;
  metric: SalaryHistoryMetric;
}

export function SalaryIncreaseComparison({ earlier, later, metric }: SalaryIncreaseComparisonProps) {
  const { colors } = useAppTheme();
  const metrics = salaryHistoryMetrics.flatMap(({ id, label }) => id !== 'all' && (metric === 'all' || metric === id) ? [{ id, label }] : []);
  const magnitude = Math.max(1, ...metrics.flatMap(({ id }) => [earlier[id], later[id]]));
  const earlierMonth = formatSalaryMonth(earlier.month);
  const laterMonth = formatSalaryMonth(later.month);
  const percent = new Intl.NumberFormat('en-ZA', { style: 'percent', maximumFractionDigits: 1, signDisplay: 'exceptZero' });

  return (
    <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Salary increase</Text>
      <Text style={[typography.body, { color: colors.muted }]}>{earlierMonth} compared with {laterMonth}</Text>
      <View style={styles.groups}>
        {metrics.map(({ id, label }) => (
          <View key={id} style={styles.group}>
            <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants" style={[styles.bars, { borderBottomColor: colors.border }]}>
              <View style={[styles.bar, { height: 88 * Math.max(0, earlier[id]) / magnitude, backgroundColor: colors.muted }]} />
              <View style={[styles.bar, { height: 88 * Math.max(0, later[id]) / magnitude, backgroundColor: colors.positive }]} />
            </View>
            <Text style={[typography.caption, { color: colors.text }]}>{label}</Text>
          </View>
        ))}
      </View>
      {metrics.map(({ id, label }) => {
        const { delta, percentage } = salaryIncreaseDelta(earlier[id], later[id]);
        const sign = delta > 0 ? '+' : delta < 0 ? '−' : '';
        return <View key={id} style={styles.values}>
          <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.text }]}>{label}</Text>
          <Text style={[typography.body, { color: colors.muted }]}>{earlierMonth}: {formatCurrency(earlier[id])}</Text>
          <Text style={[typography.body, { color: colors.text }]}>{laterMonth}: {formatCurrency(later[id])}</Text>
          <Text style={[typography.body, { color: colors.text }]}>Change: {sign}{formatCurrency(Math.abs(delta))} · {percentage === undefined ? 'Percentage unavailable' : percent.format(percentage / 100)}</Text>
        </View>;
      })}
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  groups: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  group: { alignItems: 'center', minWidth: 58, flexGrow: 1, gap: spacing.xs },
  bars: { height: 90, flexDirection: 'row', alignItems: 'flex-end', gap: spacing.xs, borderBottomWidth: 1 },
  bar: { width: 13, borderTopLeftRadius: 3, borderTopRightRadius: 3 },
  values: { gap: spacing.xs },
});
