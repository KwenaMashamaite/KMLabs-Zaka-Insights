import { Icon } from 'kmlabs.components.reactnative';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../shared/components/ConfirmationActions';
import { ChartTrack } from '../../../shared/charts/ChartTrack';
import { ChartValuesDisclosure } from '../../../shared/charts/ChartValuesDisclosure';
import { Panel } from '../../../shared/components/Panel';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { BudgetReportItem, BudgetReportStatus } from '../models/BudgetReportItem';
import type { ReportPeriod } from '../models/ReportPeriod';
import { budgetHealthChartLabel, budgetHealthChartRows, budgetHealthRows, budgetHealthStatuses } from '../viewmodels/budgetHealthRows';
import { budgetReportStatus } from '../viewmodels/budgetReportSnapshot';
import { reportMoney, reportPeriodDates, reportStatusTone, reportUsage } from '../viewmodels/reportPresentation';
import { ReportItemRows, ReportStatusPill } from './ReportCards';

const labelFor = (status: BudgetReportStatus | undefined) => budgetHealthStatuses.find(({ key }) => key === status)?.label ?? 'Status unavailable';

export function BudgetHealthAnalysis({ rows, period, currentPeriod, opening, canOpen, onOpen, openError }: {
  rows: BudgetReportItem[]; period: ReportPeriod; currentPeriod: boolean; opening?: number | 'budget'; openError?: string; canOpen: boolean; onOpen: (itemId: number) => void;
}) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  const [mode, setMode] = useWorkspacePosition<'analysis' | 'details'>('healthPanel', 'analysis');
  const [status, setStatus] = useWorkspacePosition<BudgetReportStatus>('healthStatus', 'Overspending');
  const [draft, setDraft] = useState<BudgetReportStatus>();
  const [selected, setSelected] = useWorkspacePosition<number | undefined>('healthItem', undefined);
  const [expanded, setExpanded] = useState(false);
  const matches = budgetHealthRows(rows, status, budgetReportStatus);
  const chartRows = budgetHealthChartRows(rows, status, budgetReportStatus);
  const chartLabel = budgetHealthChartLabel(status, currentPeriod);
  const max = chartRows.reduce((value, row) => Math.max(value, row.impact), 0);
  const impactTotal = budgetHealthChartRows(rows, status, budgetReportStatus, Infinity).reduce((total, row) => total + Math.round(row.impact * 100), 0) / 100;
  const item = rows.find(({ budgetItemId }) => budgetItemId === selected);
  const tone = colors.feedback[reportStatusTone(status)];
  const signed = (value: number) => (value > 0 ? '+' : value < 0 ? '−' : '') + reportMoney(Math.abs(value));

  return <View style={styles.stack}>
    <PanelTabs level="nested" label="Budget health view" value={mode} onChange={setMode}
      options={[{ value: 'analysis', label: 'Breakdown' }, { value: 'details', label: 'Item details' }]} />
    {mode === 'analysis' ? <>
      <Pressable accessibilityRole="button" accessibilityLabel={labelFor(status) + ', ' + matches.length + ' items'}
        accessibilityState={{ expanded: draft !== undefined }} onPress={() => { interact(); setDraft(status); }}>
        <Panel style={styles.row}>
          <Icon name="filter" color={colors.informationText} size={22} />
          <Text style={[typography.contentHeading, styles.grow, { color: colors.text }]}>{labelFor(status)}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{matches.length} {matches.length === 1 ? 'item' : 'items'}</Text>
          <Icon name="chevronDown" size={18} color={colors.muted} />
        </Panel>
      </Pressable>
      {matches.length ? <Panel style={styles.stack}>
        <View style={[styles.row, { flexWrap: 'wrap' }]}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{chartLabel}</Text>
          <Text style={[typography.sectionTitle, { color: tone.foreground }]}>{reportMoney(impactTotal)}</Text>
        </View>
        {max <= 0 ? <EmptyState icon="chart" compact title="No amounts to plot for this status" /> : chartRows.map(row =>
          <Pressable key={row.budgetItemId} accessibilityRole="button" accessibilityLabel={row.name + ', ' + reportMoney(row.impact)}
            onPress={() => { interact(); setSelected(row.budgetItemId); }} style={styles.bar}>
            <View style={styles.row}><Text style={[typography.body, styles.grow, { color: colors.text }]}>{row.name}</Text>
              <Text style={[typography.compactLabel, { color: colors.text }]}>{reportMoney(row.impact)}</Text>
              <Icon name="chevronRight" size={16} color={colors.muted} /></View>
            <ChartTrack percent={row.impact / max * 100} color={tone.foreground} />
          </Pressable>)}
        {chartRows.length < matches.length ? <Text style={[typography.caption, { color: colors.muted }]}>Showing the {chartRows.length} largest impacts.</Text> : null}
        <ChartValuesDisclosure title="Item values" expanded={expanded} onToggle={() => setExpanded(value => !value)}>
          <View style={styles.tableRow}>
            <Text style={[typography.caption, styles.grow, { color: colors.muted }]}>Item</Text>
            {['Target', 'Spent', 'Variance'].map(label => <Text key={label} style={[typography.caption, styles.number, { color: colors.muted }]}>{label}</Text>)}
          </View>
          {matches.map(row => <Pressable key={row.budgetItemId} accessibilityRole="button" onPress={() => { interact(); setSelected(row.budgetItemId); }}
            style={[styles.tableRow, { borderColor: colors.softBorder, borderTopWidth: StyleSheet.hairlineWidth }]}>
            <Text style={[typography.caption, styles.grow, { color: colors.text }]}>{row.name}</Text>
            <Text style={[typography.caption, styles.number, { color: colors.muted }]}>{reportMoney(row.target)}</Text>
            <Text style={[typography.caption, styles.number, { color: colors.text }]}>{reportMoney(row.spent)}</Text>
            <Text style={[typography.caption, styles.number, { color: tone.foreground }]}>{signed(row.variance)}</Text>
          </Pressable>)}
        </ChartValuesDisclosure>
      </Panel> : <EmptyState icon="budgets" compact title="No budgets in this status" message="Choose another budget health status." />}
    </> : <ReportItemRows rows={rows} onSelect={setSelected} disabled={!canOpen} />}
    {draft !== undefined ? <BottomSheet visible title="Choose budget health" onClose={() => setDraft(undefined)}
      footer={<SheetConfirmationAction confirmLabel="Show results" onConfirm={() => { setStatus(draft); setDraft(undefined); }} />}>
      {budgetHealthStatuses.map(({ key, label }) => <SelectablePanel key={key} label={label}
        description={rows.filter(row => budgetReportStatus(row.status) === key).length + ' items'}
        selected={draft === key} onPress={() => setDraft(key)} />)}
    </BottomSheet> : null}
    {item ? <BottomSheet visible title={item.name} subtitle={reportPeriodDates(period)} dismissible={opening === undefined}
      onClose={() => setSelected(undefined)} footer={<ActionButton label="Open budget item" trailingIcon="chevron-right" disabled={!canOpen}
        busy={opening === item.budgetItemId} onPress={() => onOpen(item.budgetItemId)} />}>
      <View style={styles.stack}>
        <View style={{ alignItems: 'center' }}><ReportStatusPill label={labelFor(budgetReportStatus(item.status))} status={budgetReportStatus(item.status)} /></View>
        <Panel style={styles.stack}>
          <View style={styles.row}><Text style={[typography.body, { color: colors.muted }]}>Spent</Text>
            <Text style={[typography.compactLabel, { color: colors.text }]}>{reportUsage(item.target, item.usagePercent)}{item.target > 0 ? (item.isMinimumAmount ? ' of minimum' : ' used') : ''}</Text></View>
          <Text style={[typography.display, { color: colors.text, fontWeight: '800' }]}>{reportMoney(item.spent)}</Text>
          {item.target > 0 ? <ChartTrack percent={item.usagePercent} color={colors.feedback[reportStatusTone(budgetReportStatus(item.status))].foreground} /> : null}
          <View style={styles.row}><Text style={[typography.body, { color: colors.muted }]}>{item.isMinimumAmount ? 'Minimum target' : 'Target'}</Text>
            <Text style={[typography.compactLabel, { color: colors.text }]}>{reportMoney(item.target)}</Text></View>
          <View style={[styles.tableRow, { borderColor: colors.softBorder, borderTopWidth: StyleSheet.hairlineWidth }]}><Text style={[typography.body, styles.grow, { color: colors.muted }]}>Variance</Text>
            <Text style={[typography.compactLabel, { color: colors.feedback[reportStatusTone(budgetReportStatus(item.status))].foreground }]}>{signed(item.variance)}</Text></View>
        </Panel>
        <View style={styles.row}><Icon name="info" size={18} color={colors.informationText} />
          <Text style={[typography.caption, styles.grow, { color: colors.muted }]}>Variance is the amount spent minus the target.</Text></View>
        {item.basis ? <Text style={[typography.caption, { color: colors.muted }]}>{item.basis}</Text> : null}
        {openError ? <FeedbackNotice title="Couldn’t open this budget item" message={openError} /> : null}
      </View>
    </BottomSheet> : null}
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md }, row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, justifyContent: 'space-between' },
  grow: { flex: 1, minWidth: 0 },
  bar: { gap: spacing.sm, minHeight: 48, justifyContent: 'center' },
  tableRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, paddingVertical: spacing.sm },
  number: { flex: 1.15, minWidth: 0, textAlign: 'right', fontVariant: ['tabular-nums'] },
});
