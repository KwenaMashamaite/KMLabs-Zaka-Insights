import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import Svg, { Circle } from 'react-native-svg';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { Panel } from '../../../../shared/components/Panel';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { SelectField } from '../../../../shared/components/SelectField';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { Budget } from '../../models/Budget';
import { BudgetChartType } from '../../models/BudgetChartType';
import { BudgetItem } from '../../models/BudgetItem';
import { formatCurrency } from '../../viewmodels/budgetFormatting';
import { budgetAmounts, budgetSpendRows, SpendView } from '../../viewmodels/budgetWorkspaceData';

const labels: Record<SpendView, string> = {
  budgeted: 'Budgeted spend',
  actual: 'Actual spend',
  expectations: 'Budget expectations',
};

interface BudgetBreakdownViewProps {
  budget: Budget;
  items: BudgetItem[];
  mode: SpendView;
  chartType: BudgetChartType;
  onModeChange: (mode: SpendView) => void;
  onChartTypeChange: (value: BudgetChartType) => void;
  onShowItems: () => void;
}

export function BudgetBreakdownView({ budget, items, mode, chartType, onModeChange, onChartTypeChange, onShowItems }: BudgetBreakdownViewProps) {
  const { colors } = useAppTheme();
  const [draft, setDraft] = useState<SpendView | null>(null);
  const amounts = budgetAmounts(budget, items);
  const rows = budgetSpendRows(items, mode, amounts.remaining);
  const total = mode === 'budgeted' ? budget.amount : rows.reduce((sum, row) => sum + row.amount, 0);
  const max = Math.max(1, ...rows.map((row) => Math.max(row.amount, row.target ?? 0)));
  const ringTotal = rows.reduce((sum, row) => sum + row.amount, 0);
  const ringLength = 2 * Math.PI * 48;
  const palette = [colors.positive, colors.informationText, colors.text, colors.border, colors.muted];
  let drawn = 0;
  const pie = chartType === 'pie' && mode !== 'expectations';

  return (
    <View style={styles.stack}>
      <SelectField label="Spend view" value={labels[mode]} expanded={draft !== null} onPress={() => setDraft(mode)} />
      {mode !== 'expectations' ? <SegmentedTabs label="Chart type" value={chartType} onChange={onChartTypeChange}
        options={[{ value: 'bar', label: 'Bar graph' }, { value: 'pie', label: 'Pie chart' }]} /> : null}
      {rows.length === 0 ? (
        <FeedbackNotice title="No salary allocation yet" message="Add items or import transactions for this period."
          tone="info" variant="panel" actionLabel="View budget items" onAction={onShowItems} />
      ) : (
        <>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>
            {labels[mode]}{mode !== 'expectations' ? ` · ${formatCurrency(total)}` : ''}
          </Text>
          <Panel style={styles.stack}>
            {pie ? (
              <View style={styles.ring} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
                <Svg height={120} width={120}>
                  {rows.map((row, index) => {
                    const length = row.amount / ringTotal * ringLength;
                    const offset = -drawn;
                    drawn += length;
                    return <Circle key={row.key} cx={60} cy={60} r={48} fill="none"
                      stroke={palette[index % palette.length]} strokeWidth={18}
                      strokeDasharray={[length, ringLength]} strokeDashoffset={offset} rotation={-90} originX={60} originY={60} />;
                  })}
                </Svg>
              </View>
            ) : null}
            {rows.map((row, index) => (
              <View key={row.key} style={styles.entry} accessible accessibilityLabel={`${row.name}, ${formatCurrency(row.amount)}${mode === 'expectations' && row.target !== null ? `, target ${formatCurrency(row.target)}` : ''}`}>
                <View style={styles.row}>
                  {pie ? <View style={[styles.dot, { backgroundColor: palette[index % palette.length] }]} /> : null}
                  <Text style={[typography.body, styles.label, { color: colors.text }]}>{row.name}</Text>
                  <Text style={[typography.compactLabel, { color: colors.text }]}>{formatCurrency(row.amount)}</Text>
                </View>
                {!pie ? (
                  <View style={[styles.track, { backgroundColor: colors.surfaceRaised }]}>
                    <View style={[styles.fill, { backgroundColor: colors.positive, width: `${row.amount / max * 100}%` }]} />
                    {mode === 'expectations' && row.target !== null ? (
                      <View style={[styles.marker, { backgroundColor: colors.text, left: `${Math.min(99, row.target / max * 100)}%` }]} />
                    ) : null}
                  </View>
                ) : null}
              </View>
            ))}
            {mode === 'expectations' ? <Text style={[typography.caption, { color: colors.muted }]}>Actual spend · Target marker</Text> : null}
          </Panel>
          {pie && amounts.unallocated > 0 ? <Text style={[typography.body, { color: colors.muted }]}>Unallocated included: {formatCurrency(amounts.unallocated)}</Text> : null}
          {pie && mode === 'actual' ? <Text style={[typography.body, { color: colors.muted }]}>Remaining salary is not included in actual spend.</Text> : null}
        </>
      )}
      <BottomSheet visible={draft !== null} title="Choose a spend view" onClose={() => setDraft(null)}
        footer={<SheetActionFooter>
          <ActionButton label="Cancel" variant="secondary" onPress={() => setDraft(null)} />
          <ActionButton label="Done" onPress={() => {
            if (draft !== null) onModeChange(draft);
            setDraft(null);
          }} />
        </SheetActionFooter>}>
        <View style={styles.stack}>
          <SegmentedTabs label="Spend view choices" value={draft ?? mode} onChange={setDraft}
            options={(Object.keys(labels) as SpendView[]).map((value) => ({ value, label: labels[value] }))} />
        </View>
      </BottomSheet>
    </View>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  entry: { gap: spacing.xs },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  label: { flex: 1 },
  track: { height: 7, borderRadius: radius.round, justifyContent: 'center' },
  fill: { height: 5, borderRadius: radius.round },
  marker: { width: 2, height: 13, position: 'absolute' },
  ring: { alignItems: 'center' },
  dot: { height: 8, width: 8, borderRadius: radius.round },
});
