import { ChartTrack, ChartTrackScale } from '../../../../shared/charts/ChartTrack';
import { CompositionRing } from '../../../../shared/charts/CompositionRing';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { BudgetChartType } from '../../models/BudgetChartType';
import { BudgetItemBreakdownEntry } from '../../models/BudgetItemBreakdownEntry';
import { formatCurrency } from '../../viewmodels/budgetFormatting';

interface BudgetItemBreakdownViewProps {
  chartType: BudgetChartType;
  entries: BudgetItemBreakdownEntry[];
  onChartTypeChange: (value: BudgetChartType) => void;
  total: number;
}

export function BudgetItemBreakdownView({ chartType, entries, onChartTypeChange, total }: BudgetItemBreakdownViewProps) {
  const { colors } = useAppTheme();
  const palette = [colors.positive, colors.informationText, colors.text, colors.quiet, colors.muted];
  const share = (amount: number) => (100 * amount / total).toLocaleString('en-ZA', { maximumFractionDigits: 1 }) + '%';

  return (
    <View style={styles.stack}>
      <SegmentedTabs label="Breakdown chart" value={chartType} onChange={onChartTypeChange}
        options={[{ value: 'bar', label: 'Bar graph' }, { value: 'pie', label: 'Pie chart' }]} />
      {entries.length && total > 0 ? (
        <>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Total spend · {formatCurrency(total)}</Text>
          <Panel style={styles.stack}>
            {chartType === 'pie' ? <CompositionRing slices={entries.map((entry, index) => ({
              key: entry.name, label: entry.name, fraction: entry.amount / total, color: palette[index % palette.length],
              value: formatCurrency(entry.amount) + ' · ' + share(entry.amount) + ' · ' + entry.transactionCount
                + (entry.transactionCount === 1 ? ' transaction' : ' transactions'),
            }))} /> : <ChartTrackScale maximum={total} formatValue={formatCurrency} />}
            {entries.filter((entry) => chartType === 'bar' || entry.amount <= 0).map((entry) => (
              <View key={entry.name} style={styles.stack}>
                <View style={styles.row}>
                  <Text style={[typography.body, styles.label, { color: colors.text }]}>{entry.name}</Text>
                  <Text style={[typography.body, { color: colors.text }]}>{formatCurrency(entry.amount)}</Text>
                </View>
                {chartType === 'bar' ? <ChartTrack percent={entry.amount / total * 100} /> : null}
                <Text style={[typography.caption, { color: colors.muted }]}>{entry.transactionCount} {entry.transactionCount === 1 ? 'transaction' : 'transactions'}</Text>
              </View>
            ))}
          </Panel>
        </>
      ) : <FeedbackNotice title="No breakdown available" message="No matching spend is available to break down." variant="panel" tone="info" />}
    </View>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  label: { flex: 1 },
});
