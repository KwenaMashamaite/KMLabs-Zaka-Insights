import { Icon } from 'kmlabs.components.reactnative';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ChartValuesDisclosure } from '../../../../shared/charts/ChartValuesDisclosure';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { Panel } from '../../../../shared/components/Panel';
import { EmptyState } from '../../../../shared/feedback/EmptyState';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { BudgetDailySpendPoint } from '../../models/BudgetDailySpendPoint';
import { formatCurrency } from '../../viewmodels/budgetFormatting';
import { BudgetChartSwitch } from './BudgetChartSwitch';
import { BudgetChoiceSheet } from './BudgetChoiceSheet';
import { BudgetDailySpendPlot } from './BudgetDailySpendPlot';
import { BudgetItemIcon } from './BudgetItemIcon';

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
  fromDate?: string;
  toDate?: string;
  itemIcon?: string;
}

const shortDate = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', timeZone: 'UTC' });

export function BudgetDailySpendView({ mode, onModeChange, group, groups, onGroupChange, points, total, count,
  fromDate, toDate, itemIcon }: BudgetDailySpendViewProps) {
  const { colors } = useAppTheme();
  const track = useSessionInteraction();
  const [choosing, setChoosing] = useState(false);
  const [expanded, setExpanded] = useState(false);
  const selectedIndex = group === undefined ? 0 : Math.max(0, groups.indexOf(group) + 1);
  const disabled = groups.length === 0 && group === undefined;
  const groupName = group ?? 'All groups';

  return (
    <Panel style={styles.stack}>
      <Pressable accessibilityRole="button" accessibilityLabel={`Filter daily spend, ${groupName}`}
        accessibilityState={{ expanded: choosing, disabled }} disabled={disabled}
        onPress={() => { track(); setChoosing(true); }} style={({ pressed }) => [styles.trigger, {
          borderColor: colors.border, backgroundColor: colors.surfaceRaised,
        }, pressed && styles.pressed]}>
        {group ? <BudgetItemIcon icon={itemIcon} size={24} /> : <AppArtwork name="filter" size={23} />}
        <Text style={[typography.segment, styles.title, { color: colors.text }]}>{groupName}</Text>
        <Icon name="chevronDown" size={19} color={colors.muted} />
      </Pressable>
      <View style={styles.chartGroup}>
        <BudgetChartSwitch<DailySpendMode> title="Daily spend chart" value={mode} onChange={onModeChange}
          options={[{ value: 'bars', label: 'Bars', icon: 'bars' }, { value: 'movement', label: 'Line', icon: 'line' }]} />
        {points.length ? <>
          {group ? <View style={styles.totals}>
            <Text style={[typography.sectionTitle, { color: colors.text }]}>{formatCurrency(total)}</Text>
            <Text style={[typography.body, { color: colors.muted }]}>{count} {count === 1 ? 'transaction' : 'transactions'}</Text>
          </View> : null}
          <BudgetDailySpendPlot fromDate={fromDate} toDate={toDate} points={points} line={mode === 'movement'} />
        </> : <EmptyState icon="chart" compact title="No matching transactions" message={group ? 'Choose another group to see its daily spend.' : 'No daily spend is available for this item.'} />}
      </View>
      {points.length ? (
        <ChartValuesDisclosure title="Daily values" expanded={expanded} onToggle={() => setExpanded((value) => !value)}>
          <View style={[styles.row, { borderColor: colors.softBorder }]}>
            <Text style={[typography.caption, styles.cell, { color: colors.muted }]}>Date</Text>
            <Text style={[typography.caption, styles.count, { color: colors.muted }]}>Transactions</Text>
            <Text style={[typography.caption, styles.value, { color: colors.muted }]}>Spent</Text>
          </View>
          {expanded ? points.map(({ date, amount, transactionCount }) => {
            const label = shortDate.format(new Date(date + 'T12:00:00Z'));
            return <View key={date} style={[styles.row, { borderColor: colors.softBorder }]}>
              <Text style={[typography.body, styles.cell, { color: colors.text }]}>{label}</Text>
              <Text accessibilityLabel={`${label}: ${transactionCount} ${transactionCount === 1 ? 'transaction' : 'transactions'}`}
                style={[typography.body, styles.count, { color: colors.muted }]}>{transactionCount}</Text>
              <Text style={[typography.segment, styles.value, { color: colors.text }]}>{formatCurrency(amount)}</Text>
            </View>;
          }) : null}
        </ChartValuesDisclosure>
      ) : null}
      {choosing ? <BudgetChoiceSheet title="Filter daily spend" searchable searchPlaceholder="Search groups" confirmLabel="Apply"
        options={[0, ...groups.map((_, index) => index + 1)]} selected={selectedIndex}
        labelFor={(choice) => choice ? groups[choice - 1] : 'All groups'}
        renderLeading={(choice) => choice ? <BudgetItemIcon icon={itemIcon} size={25} /> : <AppArtwork name="filter" size={25} />}
        onSelect={(choice) => onGroupChange(choice ? groups[choice - 1] : undefined)} onClose={() => setChoosing(false)} /> : null}
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  chartGroup: { gap: spacing.xs },
  trigger: { minHeight: 48, flexDirection: 'row', alignItems: 'center', borderRadius: radius.md, borderWidth: StyleSheet.hairlineWidth,
    padding: spacing.sm, gap: spacing.sm },
  title: { flex: 1, minWidth: 0 },
  pressed: { opacity: 0.78 },
  totals: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'baseline', gap: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'baseline', gap: spacing.xs, paddingTop: spacing.sm, borderTopWidth: StyleSheet.hairlineWidth },
  cell: { flex: 1, minWidth: 0 },
  count: { flex: 1, minWidth: 0, textAlign: 'center' },
  value: { flex: 1.2, minWidth: 0, textAlign: 'right', fontVariant: ['tabular-nums'] },
});
