import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { ChartTrack } from '../../../../shared/charts/ChartTrack';
import { Panel } from '../../../../shared/components/Panel';
import { EmptyState } from '../../../../shared/feedback/EmptyState';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { BudgetChartType } from '../../models/BudgetChartType';
import type { BudgetItemBreakdownEntry } from '../../models/BudgetItemBreakdownEntry';
import { breakdownPaletteColor } from '../../viewmodels/budgetBreakdownPresentation';
import { formatCurrency } from '../../viewmodels/budgetFormatting';
import { BudgetBreakdownRing } from './BudgetBreakdownRing';
import { BudgetChartSwitch } from './BudgetChartSwitch';

interface BudgetItemBreakdownViewProps {
  chartType: BudgetChartType;
  entries: BudgetItemBreakdownEntry[];
  onChartTypeChange: (value: BudgetChartType) => void;
  total: number;
}

const percentage = new Intl.NumberFormat('en-ZA', { minimumFractionDigits: 1, maximumFractionDigits: 1, style: 'percent' });

export function BudgetItemBreakdownView({ chartType, entries, onChartTypeChange, total }: BudgetItemBreakdownViewProps) {
  const { colors, themeMode } = useAppTheme();
  const { width } = useWindowDimensions();
  const pie = chartType === 'pie';
  const rows = entries.map((entry, index) => ({ ...entry, key: entry.name, target: null, icon: undefined,
    color: breakdownPaletteColor(index, themeMode) }));
  const chartWidth = Math.max(110, Math.min(184, width - 2 * spacing.screen - 2 * spacing.md));

  return (
    <Panel style={styles.stack}>
      <View style={styles.chartGroup}>
        <BudgetChartSwitch<BudgetChartType> title="Breakdown chart" value={chartType} onChange={onChartTypeChange}
          options={[{ value: 'bar', label: 'Bars', icon: 'horizontal' }, { value: 'pie', label: 'Pie chart', icon: 'pie' }]} />
        {rows.length > 0 && total > 0 ? <>
          {pie ? <BudgetBreakdownRing label="Total spent" total={total} rows={rows} value="amount" size={chartWidth} /> : null}
          <View style={styles.row}>
            <Text style={[typography.caption, styles.label, { color: colors.muted }]}>Group</Text>
            <Text style={[typography.caption, styles.right, { color: colors.muted }]}>Amount and share</Text>
          </View>
        </> : <EmptyState icon="chart" compact title="No breakdown available" message="No matching spend is available to break down." />}
      </View>
      {rows.length > 0 && total > 0 ? rows.map((entry) => {
          const fraction = entry.amount / total;
          const share = fraction > 0 && fraction < 0.001 ? '<' + percentage.format(0.001) : percentage.format(fraction);
          const count = `${entry.transactionCount} ${entry.transactionCount === 1 ? 'transaction' : 'transactions'}`;
          return <View key={entry.key} style={[styles.group, { borderColor: colors.softBorder }]}>
            <View style={styles.row}>
              {pie ? <View accessibilityElementsHidden style={[styles.swatch, { backgroundColor: entry.color }]} /> : null}
              <Text style={[typography.segment, styles.label, { color: colors.text }]}>{entry.name}</Text>
              <Text style={[typography.segment, styles.right, { color: colors.text }]}>{formatCurrency(entry.amount)}</Text>
            </View>
            {!pie ? <ChartTrack percent={fraction * 100} color={colors.informationText} /> : null}
            <View style={[styles.row, pie && styles.indented]}>
              <Text style={[typography.caption, styles.label, { color: colors.muted }]}>{count}</Text>
              <Text style={[typography.caption, styles.right, { color: pie ? colors.muted : colors.informationText }]}>{share}</Text>
            </View>
          </View>;
        }) : null}
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  chartGroup: { gap: spacing.xs },
  row: { flexDirection: 'row', alignItems: 'baseline', gap: spacing.sm },
  group: { gap: spacing.sm, borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.md },
  label: { flex: 1, minWidth: 0 },
  right: { flexShrink: 1, maxWidth: '52%', fontVariant: ['tabular-nums'], textAlign: 'right' },
  swatch: { width: 8, height: 8, borderRadius: radius.sm, alignSelf: 'center' },
  indented: { paddingStart: 8 + spacing.sm },
});
