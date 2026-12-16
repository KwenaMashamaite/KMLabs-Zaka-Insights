import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { CartesianChart } from '../../../../shared/charts/CartesianChart';
import { datePosition } from '../../../../shared/charts/chartScale';
import { Panel } from '../../../../shared/components/Panel';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { SelectField } from '../../../../shared/components/SelectField';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { BudgetDailySpendPoint } from '../../models/BudgetDailySpendPoint';
import { formatCurrency, formatShortDate } from '../../viewmodels/budgetFormatting';
import { BudgetChoiceSheet } from './BudgetChoiceSheet';

export type DailySpendMode = 'bars' | 'movement';

interface BudgetDailySpendViewProps {
  mode: DailySpendMode;
  onModeChange: (mode: DailySpendMode) => void;
  group?: string;
  groups: string[];
  onGroupChange: (group?: string) => void;
  points: BudgetDailySpendPoint[];
  total: number;
  count: number;
}

export function BudgetDailySpendView({ mode, onModeChange, group, groups, onGroupChange, points, total, count }: BudgetDailySpendViewProps) {
  const { colors } = useAppTheme();
  const [choosing, setChoosing] = useState(false);

  return (
    <View style={styles.stack}>
      <Panel style={styles.stack}>
        <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.muted }]}>Chart view</Text>
        <SegmentedTabs level="nested" label="Daily spend chart" value={mode} onChange={onModeChange}
          options={[{ value: 'bars', label: 'Daily spend' }, { value: 'movement', label: 'Movement' }]} />
        <SelectField label="Composition" value={group ?? 'All breakdowns'} onPress={() => setChoosing(true)} expanded={choosing}
          disabled={groups.length === 0 && group === undefined} />
      </Panel>
      {points.length ? (
        <Panel style={styles.stack}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{formatCurrency(total)} · {count} {count === 1 ? 'transaction' : 'transactions'}</Text>
          {mode === 'movement' ? <Text style={[typography.caption, { color: colors.muted }]}>
            Movement shows how daily spending changes over time, not a running total.
          </Text> : null}
          <CartesianChart
            points={points.map(({ date, amount }) => ({ key: date, label: formatShortDate(date),
              detailLabel: date, position: datePosition(date, 'day'), values: [amount] }))}
            series={[{ label: 'Daily spend', color: colors.positive, kind: mode === 'movement' ? 'line' : 'bar' }]}
            formatValue={formatCurrency} unitLabel="Amount (ZAR)" valueLabel="daily values" />
        </Panel>
      ) : <FeedbackNotice title="No matching transactions" message={group ? 'Try changing the composition filter.' : 'No daily spend is available for this item.'} variant="panel" tone="info" />}
      {choosing ? <BudgetChoiceSheet title="Filter spend composition" searchable options={[0, ...groups.map((_, index) => index + 1)]}
        selected={group ? groups.indexOf(group) + 1 : 0} labelFor={(choice) => choice ? groups[choice - 1] : 'All breakdowns'}
        onSelect={(choice) => onGroupChange(choice ? groups[choice - 1] : undefined)} onClose={() => setChoosing(false)} /> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
});
