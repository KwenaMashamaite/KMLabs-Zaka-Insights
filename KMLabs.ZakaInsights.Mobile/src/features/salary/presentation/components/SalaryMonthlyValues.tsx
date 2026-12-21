import { ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { ChartValuesDisclosure } from '../../../../shared/charts/ChartValuesDisclosure';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { SalaryHistoryPoint } from '../../models/SalaryHistoryPoint';
import { groupSalaryOverviewYears, salaryMonthLabel, type salaryOverviewMonths } from '../../viewmodels/salaryHistoryOverview';
import { formatCurrency } from '../../viewmodels/salaryPayslipList';

interface SalaryMonthlyValuesProps {
  months: ReturnType<typeof salaryOverviewMonths>;
  series: readonly { id: Exclude<keyof SalaryHistoryPoint, 'month'>; label: string; color: string }[];
  latestMonth?: string;
  expanded: boolean;
  onToggle: () => void;
}

export function SalaryMonthlyValues({ months, series, latestMonth, expanded, onToggle }: SalaryMonthlyValuesProps) {
  const { colors } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const labelWidth = Math.max(83, 80 * fontScale);
  const amountWidth = Math.max(77, 76 * fontScale);

  return (
    <ChartValuesDisclosure title="Monthly values" expanded={expanded} onToggle={onToggle}
      leading={<AppArtwork name="calendar" size={22} />}>
      {expanded ? groupSalaryOverviewYears(months).map(({ year, months: yearMonths }) => (
        <ScrollView key={year} horizontal nestedScrollEnabled directionalLockEnabled accessibilityLabel={`${year} monthly values`}
          contentContainerStyle={styles.tableContainer} showsHorizontalScrollIndicator>
          <View>
            <View style={[styles.row, styles.yearHeader, { backgroundColor: colors.surfaceRaised }]}>
              <Text accessibilityRole="header" style={[typography.compactLabel, { width: labelWidth, color: colors.muted }]}>{year}</Text>
              {yearMonths.map(({ month }) => <Text key={month} style={[typography.compactLabel, styles.value,
                { width: amountWidth, color: month === latestMonth ? colors.informationText : colors.text }]}>{salaryMonthLabel(month)}</Text>)}
            </View>
            {series.map(({ id, label, color }) => (
              <View key={id} style={[styles.row, styles.tableRow, { borderColor: colors.softBorder }]}>
                <View style={[styles.metric, { width: labelWidth }]}>
                  <View accessible={false} style={[styles.dot, { backgroundColor: color }]} />
                  <Text style={[typography.caption, styles.title, { color: colors.text }]}>{label}</Text>
                </View>
                {yearMonths.map(({ month, actual }) => {
                  const value = actual && Number.isFinite(actual[id]) ? formatCurrency(actual[id]) : '—';
                  return <Text key={month} accessibilityLabel={`${salaryMonthLabel(month, true, true)}, ${label}: ${value === '—' ? 'No payslip value' : value}`}
                    style={[month === latestMonth ? typography.compactLabel : typography.caption, styles.value,
                      { width: amountWidth, color: actual ? colors.text : colors.muted }]}>{value}</Text>;
                })}
              </View>
            ))}
          </View>
        </ScrollView>
      )) : null}
    </ChartValuesDisclosure>
  );
}

const styles = StyleSheet.create({
  title: { flex: 1, minWidth: 0 },
  tableContainer: { paddingBottom: spacing.sm },
  row: { flexDirection: 'row', gap: spacing.xs, alignItems: 'center', paddingHorizontal: spacing.xs, paddingVertical: spacing.sm },
  yearHeader: { borderRadius: radius.sm },
  tableRow: { borderBottomWidth: StyleSheet.hairlineWidth },
  metric: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  dot: { width: 8, height: 8, borderRadius: 2 },
  value: { textAlign: 'right', fontVariant: ['tabular-nums'] },
});
