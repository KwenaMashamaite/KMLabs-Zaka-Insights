import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { ChartLegend } from '../../../../shared/charts/ChartLegend';
import { ChartTrack, ChartTrackScale } from '../../../../shared/charts/ChartTrack';
import { Panel } from '../../../../shared/components/Panel';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { Budget } from '../../models/Budget';
import type { BudgetChartType } from '../../models/BudgetChartType';
import type { BudgetItem } from '../../models/BudgetItem';
import { breakdownData, spendOptions, targetDifference, type BreakdownRow } from '../../viewmodels/budgetBreakdownPresentation';
import { formatCurrency } from '../../viewmodels/budgetFormatting';
import { budgetAmounts, type SpendView } from '../../viewmodels/budgetWorkspaceData';
import { BudgetBreakdownControls } from './BudgetBreakdownControls';
import { BudgetBreakdownRing } from './BudgetBreakdownRing';
import { BudgetItemIcon } from './BudgetItemIcon';

interface BudgetBreakdownViewProps {
  budget: Budget;
  items: BudgetItem[];
  mode: SpendView;
  chartType: BudgetChartType;
  onModeChange: (mode: SpendView) => void;
  onChartTypeChange: (value: BudgetChartType) => void;
  onShowItems: () => void;
}

const formatAxis = (value: number) => 'R' + value.toLocaleString('en-ZA', { maximumFractionDigits: 2 });
const formatShare = (amount: number, total: number) => (total > 0 ? amount / total : 0)
  .toLocaleString('en-ZA', { style: 'percent', maximumFractionDigits: 1 });

export function BudgetBreakdownView({ budget, items, mode, chartType, onModeChange, onChartTypeChange, onShowItems }: BudgetBreakdownViewProps) {
  const { colors, themeMode } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const { rows, total, targetTotal, maximum } = breakdownData(items, mode, budgetAmounts(budget, items).remaining, themeMode);
  const compare = mode === 'expectations';
  const totalLabel = mode === 'budgeted' ? 'Total budgeted' : 'Total spent';
  const icon = spendOptions.find(({ value }) => value === mode)?.icon;
  const stacked = width < 350 || fontScale > 1.3;
  const singleSize = Math.min(258, Math.max(132, width - 76));
  const pairedSize = stacked ? singleSize : Math.min(186, Math.floor((width - 76) / 2));

  return (
    <View style={styles.stack}>
      <BudgetBreakdownControls mode={mode} chartType={chartType} onModeChange={onModeChange} onChartTypeChange={onChartTypeChange} />
      {!rows.length ? (
        <FeedbackNotice title={mode === 'actual' ? 'No spending to show' : 'No budget breakdown yet'}
          message={mode === 'actual' ? 'No transactions matched budget items for this period.' : 'Add budget items for this period to see a breakdown.'}
          tone="info" variant="panel" actionLabel="View budget items" onAction={onShowItems} />
      ) : chartType === 'pie' ? (
        <>
          <Panel>
            <View style={[styles.rings, compare && !stacked && styles.sideBySide]}>
              <BudgetBreakdownRing label={compare ? 'Actual' : totalLabel} rows={rows} total={total}
                size={compare ? pairedSize : singleSize} value="amount" icon={compare ? undefined : icon} />
              {compare ? <BudgetBreakdownRing label="Target" rows={rows} total={targetTotal} size={pairedSize} value="target" /> : null}
            </View>
          </Panel>
          <BreakdownTable rows={rows} total={total} compare={compare} stacked={stacked} />
        </>
      ) : (
        <>
          {!compare ? (
            <Panel style={styles.totalCard}>
              {icon ? <AppArtwork name={icon} size={42} /> : null}
              <View style={styles.name}>
                <Text style={[typography.caption, { color: colors.muted }]}>{totalLabel}</Text>
                <Text style={[typography.contentHeading, { color: colors.text, fontVariant: ['tabular-nums'] }]}>{formatCurrency(total)}</Text>
              </View>
            </Panel>
          ) : null}
          <Panel style={styles.stack}>
            {compare ? (
              <View style={[styles.legend, { borderColor: colors.softBorder }]}>
                <ChartLegend entries={[
                  { label: 'Actual spend', color: colors.positive }, { label: 'Target', color: colors.text, shape: 'line' },
                ]} />
              </View>
            ) : null}
            <View style={!compare && styles.indentedScale}><ChartTrackScale maximum={maximum} formatValue={formatAxis} /></View>
            {rows.map((row, index) => (
              <BreakdownBar key={row.key} row={row} first={index === 0} compare={compare} maximum={maximum} />
            ))}
          </Panel>
        </>
      )}
    </View>
  );
}

function BreakdownBar({ row, first, compare, maximum }: { row: BreakdownRow; first: boolean; compare: boolean; maximum: number }) {
  const { colors } = useAppTheme();
  const difference = compare ? targetDifference(row.amount, row.target) : undefined;
  const differenceLabel = difference?.status === 'at' ? 'On target'
    : difference ? `${formatCurrency(difference.amount)} ${difference.status}` : undefined;
  const targetText = compare && row.target !== null ? `Target ${formatCurrency(row.target)}` : undefined;
  const amount = compare && row.amount === 0 ? '—' : formatCurrency(row.amount);
  const ink = difference?.status === 'over' ? colors.feedback.warning.foreground : colors.feedback.success.foreground;
  return (
    <View accessible accessibilityLabel={[
      row.name, formatCurrency(row.amount), targetText, differenceLabel,
    ].filter(Boolean).join(', ')} style={[styles.divided, !first && { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }]}>
      <View style={styles.row}>
        {!compare ? <View style={[styles.iconTile, { backgroundColor: colors.surfaceRaised, borderColor: colors.softBorder }]}>
          <BudgetItemIcon icon={row.icon} size={28} />
        </View> : null}
        <View style={styles.barContent}>
          <View style={styles.rowWrap}>
            {compare ? <BudgetItemIcon icon={row.icon} size={25} /> : null}
            <Text style={[typography.compactLabel, styles.name, { color: colors.text }]}>{row.name}</Text>
            <Text style={[typography.compactLabel, styles.amount, { color: colors.text }]}>{amount}</Text>
          </View>
          <ChartTrack color={compare ? colors.positive : row.color} percent={row.amount / maximum * 100}
            marker={compare && row.target !== null ? row.target / maximum * 100 : undefined} />
          {targetText ? <View style={styles.rowWrap}>
            <Text style={[typography.caption, styles.name, { color: colors.muted }]}>{targetText}</Text>
            {differenceLabel ? <Text style={[typography.captionPill, styles.amount, { color: ink }]}>{differenceLabel}</Text> : null}
          </View> : null}
        </View>
      </View>
    </View>
  );
}

function BreakdownTable({ rows, total, compare, stacked }: { rows: BreakdownRow[]; total: number; compare: boolean; stacked: boolean }) {
  const { colors } = useAppTheme();
  return <Panel>
    <View style={styles.tableLine} accessibilityRole="header">
      <Text style={[typography.caption, styles.name, { color: colors.muted }]}>Category</Text>
      {!stacked ? <>
        <Text style={[typography.caption, styles.moneyColumn, { color: colors.muted }]}>{compare ? 'Actual' : 'Amount'}</Text>
        <Text style={[typography.caption, compare ? styles.moneyColumn : styles.shareColumn, { color: colors.muted }]}>{compare ? 'Target' : 'Share'}</Text>
      </> : null}
    </View>
    {rows.map((row) => {
      const amount = compare && row.amount === 0 ? '—' : formatCurrency(row.amount);
      const secondary = compare ? (row.target === null ? '—' : formatCurrency(row.target)) : formatShare(row.amount, total);
      const primaryLabel = compare ? 'Actual' : 'Amount';
      const secondaryLabel = compare ? 'Target' : 'Share';
      return (
        <View key={row.key} accessible accessibilityLabel={`${row.name}, ${primaryLabel} ${formatCurrency(row.amount)}, ${secondaryLabel} ${secondary}`}
          style={[styles.tableLine, stacked && styles.stackedLine, { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }]}>
          <View style={[styles.row, styles.name]}>
            {compare ? <View style={[styles.swatch, { backgroundColor: row.color }]} />
              : <BudgetItemIcon icon={row.icon} size={28} />}
            <Text style={[typography.compactLabel, styles.name, { color: colors.text }]}>{row.name}</Text>
          </View>
          <View style={[styles.tableValues, stacked && styles.stackedValues]}>
            <Text style={[typography.compactLabel, stacked ? styles.name : styles.moneyColumn, { color: colors.text }]}>
              {stacked ? `${primaryLabel} ` : ''}{amount}
            </Text>
            <Text style={[typography.compactLabel, styles.amount, !stacked && (compare ? styles.moneyColumn : styles.shareColumn),
              { color: compare ? colors.muted : row.color }]}>
              {stacked ? `${secondaryLabel} ` : ''}{secondary}
            </Text>
          </View>
        </View>
      );
    })}
  </Panel>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  totalCard: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  rowWrap: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', columnGap: spacing.sm, rowGap: 2 },
  barContent: { flex: 1, gap: spacing.xs },
  divided: { paddingTop: spacing.sm },
  iconTile: { borderWidth: StyleSheet.hairlineWidth, padding: 2, borderRadius: radius.sm },
  indentedScale: { paddingLeft: 32 + spacing.sm },
  legend: { paddingBottom: spacing.sm, borderBottomWidth: StyleSheet.hairlineWidth },
  name: { flex: 1, minWidth: 0 },
  amount: { textAlign: 'right', fontVariant: ['tabular-nums'], marginLeft: 'auto' },
  rings: { alignItems: 'center', gap: spacing.sm },
  sideBySide: { flexDirection: 'row', justifyContent: 'center' },
  tableLine: { flexDirection: 'row', alignItems: 'center', paddingVertical: spacing.sm, gap: spacing.xs },
  stackedLine: { flexDirection: 'column', alignItems: 'stretch' },
  tableValues: { flexDirection: 'row', alignItems: 'baseline', gap: spacing.xs },
  stackedValues: { flexWrap: 'wrap', paddingLeft: spacing.sm },
  moneyColumn: { width: 92, textAlign: 'right', fontVariant: ['tabular-nums'] },
  shareColumn: { width: 55, textAlign: 'right', fontVariant: ['tabular-nums'] },
  swatch: { width: 10, height: 10, borderRadius: 3 },
});
