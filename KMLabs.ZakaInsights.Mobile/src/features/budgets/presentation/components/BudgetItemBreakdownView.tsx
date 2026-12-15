import Svg, { Circle } from 'react-native-svg';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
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
  const circumference = 2 * Math.PI * 48;
  const palette = [colors.positive, colors.informationText, colors.text, colors.border, colors.muted];
  let offset = 0;

  return (
    <View style={styles.stack}>
      <SegmentedTabs label="Breakdown chart" value={chartType} onChange={onChartTypeChange}
        options={[{ value: 'bar', label: 'Bar graph' }, { value: 'pie', label: 'Pie chart' }]} />
      {entries.length && total > 0 ? (
        <>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Total spend · {formatCurrency(total)}</Text>
          <Panel style={styles.stack}>
            {chartType === 'pie' ? (
              <View style={styles.ring} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
                <Svg height={120} width={120}>
                  {entries.filter((entry) => entry.amount > 0).map((entry, index) => {
                    const length = entry.amount / total * circumference;
                    const start = -offset;
                    offset += length;
                    return <Circle key={entry.name} cx={60} cy={60} r={48} fill="none" strokeWidth={18}
                      stroke={palette[index % palette.length]} strokeDasharray={[length, circumference]}
                      strokeDashoffset={start} rotation={-90} originX={60} originY={60} />;
                  })}
                </Svg>
              </View>
            ) : null}
            {entries.map((entry, index) => (
              <View key={entry.name} style={styles.stack}>
                <View style={styles.row}>
                  {chartType === 'pie' && entry.amount > 0 ? <View style={[styles.dot, { backgroundColor: palette[index % palette.length] }]} /> : null}
                  <Text style={[typography.body, styles.label, { color: colors.text }]}>{entry.name}</Text>
                  <Text style={[typography.body, { color: colors.text }]}>{formatCurrency(entry.amount)}</Text>
                </View>
                {chartType === 'bar' ? <View style={[styles.track, { backgroundColor: colors.surfaceRaised }]}>
                  <View style={[styles.track, { backgroundColor: colors.positive, width: `${entry.amount / total * 100}%` }]} />
                </View> : null}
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
  ring: { alignItems: 'center' },
  dot: { width: 8, height: 8, borderRadius: radius.round },
  track: { height: 5, borderRadius: radius.round },
});
