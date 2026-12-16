import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import Svg, { Circle, Line, Polyline, Rect } from 'react-native-svg';
import { ActionButton } from '../../../../shared/components/ActionButton';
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
  const [showValues, setShowValues] = useState(false);
  const max = Math.max(1, ...points.map((point) => point.amount));
  const gap = 290 / Math.max(1, points.length);
  const x = (index: number) => 20 + gap * (index + 0.5);
  const y = (amount: number) => 160 - amount / max * 130;
  const bar = Math.min(36, gap * 0.65);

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
          <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
            <Svg height={160} width="100%" viewBox="0 0 330 175">
              {[30, 95, 160].map((row) => <Line key={row} x1={20} x2={310} y1={row} y2={row} stroke={colors.softBorder} strokeWidth={1} />)}
              {mode === 'bars' ? points.map((point, index) => (
                <Rect key={point.date} x={x(index) - bar / 2} y={y(point.amount)} width={bar} height={160 - y(point.amount)} rx={2} fill={colors.positive} />
              )) : <>
                <Polyline points={points.map((point, index) => `${x(index)},${y(point.amount)}`).join(' ')}
                  fill="none" stroke={colors.positive} strokeWidth={2} />
                {points.map((point, index) => <Circle key={point.date} cx={x(index)} cy={y(point.amount)} r={3} fill={colors.positive} />)}
              </>}
            </Svg>
          </View>
          <View style={styles.labels}>
            <Text style={[typography.caption, { color: colors.muted }]}>{formatShortDate(points[0].date)}</Text>
            {points.length > 1 ? <Text style={[typography.caption, { color: colors.muted }]}>{formatShortDate(points[points.length - 1].date)}</Text> : null}
          </View>
          <ActionButton label={showValues ? 'Hide daily values' : 'View daily values'} variant="text" onPress={() => setShowValues(!showValues)} />
          {showValues ? points.map((point) => (
            <View key={point.date} style={styles.labels}>
              <Text style={[typography.body, { color: colors.text }]}>{formatShortDate(point.date)}</Text>
              <Text style={[typography.body, { color: colors.text }]}>{formatCurrency(point.amount)}</Text>
            </View>
          )) : null}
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
  labels: { flexDirection: 'row', justifyContent: 'space-between', gap: spacing.sm },
});
