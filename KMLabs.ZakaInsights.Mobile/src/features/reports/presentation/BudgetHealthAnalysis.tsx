import { EmptyState } from '../../../shared/feedback/EmptyState';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../shared/components/ConfirmationActions';
import { ChartTrack, ChartTrackScale } from '../../../shared/charts/ChartTrack';
import { Panel } from '../../../shared/components/Panel';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { SelectField } from '../../../shared/components/SelectField';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { BudgetReportItem, BudgetReportStatus } from '../models/BudgetReportItem';
import { budgetHealthChartLabel, budgetHealthChartRows, budgetHealthRows, budgetHealthStatuses } from '../viewmodels/budgetHealthRows';
import { budgetReportStatus } from '../viewmodels/budgetReportSnapshot';

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
const percent = (value: number) => value.toLocaleString('en-ZA', { maximumFractionDigits: 1 }) + '%';
const labelFor = (status: BudgetReportStatus | undefined) => budgetHealthStatuses.find(({ key }) => key === status)?.label ?? 'Status unavailable';

export function BudgetHealthAnalysis({ rows, currentPeriod, opening, canOpen, onOpen, openError }: {
  rows: BudgetReportItem[]; currentPeriod: boolean; opening?: number | 'budget'; openError?: string; canOpen: boolean; onOpen: (itemId: number) => void;
}) {
  const { colors } = useAppTheme();
  const [mode, setMode] = useWorkspacePosition<'analysis' | 'details'>('healthPanel', 'analysis');
  const [status, setStatus] = useWorkspacePosition<BudgetReportStatus>('healthStatus', 'Overspending');
  const [draft, setDraft] = useState<BudgetReportStatus>();
  const [selected, setSelected] = useWorkspacePosition<number | undefined>('healthItem', undefined);
  const matches = budgetHealthRows(rows, status, budgetReportStatus);
  const chartRows = budgetHealthChartRows(rows, status, budgetReportStatus);
  const chartLabel = budgetHealthChartLabel(status, currentPeriod);
  const max = chartRows.reduce((value, row) => Math.max(value, row.impact), 0);
  const item = rows.find(({ budgetItemId }) => budgetItemId === selected);

  function facts(row: BudgetReportItem) {
    return [ ['Status', labelFor(budgetReportStatus(row.status))], ['Target', money.format(row.target)],
      ['Actual', money.format(row.spent)], ['Usage', percent(row.usagePercent)], ['Impact', money.format(row.variance)] ]
      .map(([label, value]) => <View key={label} style={styles.row}><Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
        <Text style={[typography.body, { color: colors.text }]}>{value}</Text></View>);
  }

  return <View style={styles.stack}>
    <PanelTabs level="nested" label="Budget health view" value={mode} onChange={setMode}
      options={[{ value: 'analysis', label: 'Analysis' }, { value: 'details', label: 'Item details' }]} />
    {mode === 'analysis' ? <SelectField label="Budget health" value={labelFor(status)} expanded={draft !== undefined} onPress={() => setDraft(status)} /> : null}
    {mode === 'analysis' && chartRows.length ? <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{chartLabel}</Text>
      {max <= 0 ? <EmptyState icon="chart" compact title="No amounts to plot for this status" /> : <>
        <ChartTrackScale maximum={max} formatValue={(value) => money.format(value)} />
        {chartRows.map((row) =>
        <View key={row.budgetItemId} accessible accessibilityLabel={row.name + ', ' + chartLabel + ', ' + money.format(row.impact)} style={{ gap: spacing.xs }}>
          <View style={styles.row}>
            <Text style={[typography.body, { color: colors.text, flexShrink: 1 }]}>{row.name}</Text>
            <Text style={[typography.compactLabel, { color: colors.muted }]}>{money.format(row.impact)}</Text>
          </View>
          <ChartTrack percent={row.impact / max * 100} color={status === 'Overspending' ? colors.error : colors.informationText} />
        </View>)}
      </>}
    </Panel> : null}
    {(mode === 'analysis' ? matches : rows).map((row) => <Panel key={row.budgetItemId} style={styles.stack}>
      <SheetAction icon="budgets" label={row.name} hint={labelFor(budgetReportStatus(row.status)) + ' · ' + percent(row.usagePercent)}
        onPress={() => setSelected(row.budgetItemId)} />
      {mode === 'analysis' ? facts(row) : null}
    </Panel>)}
    {mode === 'analysis' && !matches.length ? <EmptyState icon="budgets" compact title="No budgets in this status" message="Choose another budget health status." /> : null}
    {draft !== undefined ? <BottomSheet visible title="Choose budget health" onClose={() => setDraft(undefined)}
      footer={<SheetConfirmationAction confirmLabel="Show results" onConfirm={() => { setStatus(draft); setDraft(undefined); }} />}>
      {budgetHealthStatuses.map(({ key, label }) => <SelectablePanel key={key} label={label} selected={draft === key} onPress={() => setDraft(key)} />)}
    </BottomSheet> : null}
    {item ? <BottomSheet visible title={item.name} subtitle="Budget item details" dismissible={opening === undefined}
      onClose={() => setSelected(undefined)} footer={<ActionButton label="Continue to budgets" disabled={!canOpen}
        busy={opening === item.budgetItemId} onPress={() => onOpen(item.budgetItemId)} />}>
      {facts(item)}
      {openError ? <FeedbackNotice title="Couldn’t open this budget item" message={openError} /> : null}
      {item.basis ? <Text style={[typography.caption, { color: colors.muted }]}>{item.basis}</Text> : null}
    </BottomSheet> : null}
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md }, row: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, justifyContent: 'space-between' },
});
