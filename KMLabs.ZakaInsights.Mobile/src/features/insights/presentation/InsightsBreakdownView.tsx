import { EmptyState } from '../../../shared/feedback/EmptyState';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { SelectField } from '../../../shared/components/SelectField';
import { useCallback, useState } from 'react';
import { Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';
import type { TransactionRecord } from '../../transactions/models/TransactionRecord';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import { loadTransactionLedger } from '../../transactions/viewmodels/loadTransactionLedger';
import { formatMoney, formatTransactionPeriod } from '../../transactions/viewmodels/transactionFormatting';
import { DerivedCategoryBreakdownChart } from '../../transactions/presentation/components/DerivedCategoryBreakdownChart';
import { LedgerTransactionRow } from '../../transactions/presentation/components/LedgerTransactionRow';
import { aggregateInsightItems, insightCategoryRows, insightSpendingRows } from '../viewmodels/insightBreakdown';

type ViewMode = 'bars' | 'pie' | 'transactions';

export function InsightsBreakdownView({ client, selected, filter, onBack, onFilters, onCategory, onSettings, onRecord }: {
  client: Pick<ITransactionsApiClient, 'queryTransactions' | 'getAccounts'>; selected?: string; filter: TransactionFilterState;
  onBack: () => void; onFilters: () => void; onCategory: (category: string) => void; onSettings: () => void;
  onRecord: (record: TransactionRecord) => void;
}) {
  const { colors } = useAppTheme();
  const [aggregateLabel, setAggregateLabel] = useState<string>();
  const [showSummaryPicker, setShowSummaryPicker] = useState(false);
  const [mode, setMode] = useWorkspacePosition<ViewMode>('insightsChart', 'bars');
  const load = useCallback((signal: AbortSignal) => loadTransactionLedger(client, selected ? { ...filter, category: selected } : filter,
    filter, signal, undefined), [client, filter, selected]);
  const state = useLoadBoundary('insights-breakdown:' + JSON.stringify([filter, selected]), load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const summary = state.data;
  const records = summary?.transactions ?? [];
  const categories = insightCategoryRows(summary?.summaries ?? []);
  const summaries = summary?.summaries ?? [];
  const aggregate = summaries.find(({ name }) => name === aggregateLabel) ?? summaries[0];
  const aggregateItems = aggregateInsightItems(aggregate);
  const charts = selected ? insightSpendingRows(records) : [];
  const currencyFacts = ['Money in', 'Money out', 'Fees'].map((label) => ({
    label, amount: summary?.summaries.find((row) => row.name.toLowerCase() === label.toLowerCase())?.total,
  }));

  return <Screen backdrop="home" header={<ScreenHeader eyebrow="Insights" title={selected ?? 'Category breakdown'} description={selected ? 'See the transactions that make up this category.' : 'See where your money came from and where it went.'}
    subtitle={formatTransactionPeriod(filter, true)} onBack={onBack}
    action={!selected ? <ActionButton label="Filters and sort" onPress={onFilters} variant="secondary" /> : undefined} />} refreshControl={refreshControl}>
    <LoadBoundary state={state} loadingLabel="Loading scoped transactions" failureTitle="Couldn’t load this breakdown"
      empty={records.length === 0 && categories.length === 0} emptyTitle="No transactions in this scope"
      emptyMessage="Try a different period or check your account filters." onRetry={refresh}>
      <View style={{ gap: spacing.md }}>
        <Panel style={{ gap: spacing.xs }}>
          {currencyFacts.map(({ label, amount }) => <View key={label} style={{ flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm }}>
            <Text style={[typography.body, { color: colors.muted }]}>{label}</Text>
            <Text style={[typography.compactLabel, { color: colors.text }]}>{typeof amount === 'number' ? formatMoney(amount) : 'Unavailable'}</Text>
          </View>)}
        </Panel>
        {selected ? <>
          <PanelTabs<ViewMode> label="Category view" value={mode} onChange={setMode}
            options={[{ value: 'bars', label: 'Bars' }, { value: 'pie', label: 'Pie' }, { value: 'transactions', label: 'Transactions' }]} />
          {mode === 'transactions' ? records.map((row) => <LedgerTransactionRow key={row.provider + '/' + row.id + '/' + row.date}
            transaction={row} showBalance={false} showDate onPress={() => onRecord(row)} />) : charts.length
            ? <DerivedCategoryBreakdownChart items={charts} mode={mode} /> : <EmptyState icon="chart" compact title="No spending to plot" />}
          <SheetAction label="Category settings" icon="category" onPress={onSettings} />
        </> : <>
          {aggregate ? <>
            <SelectField label="Summary" value={aggregate.name} expanded={showSummaryPicker} onPress={() => setShowSummaryPicker(true)} />
            {aggregateItems.length ? <DerivedCategoryBreakdownChart items={aggregateItems} mode="bars" />
              : <EmptyState icon="chart" compact title="No breakdown for this summary" />}
          </> : <EmptyState icon="chart" compact title="No summaries available for this scope" />}
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Summary by category</Text>
          {categories.map(({ category, totals }) => {
            const hint = 'In ' + formatMoney(totals['money in']) + ' · Out ' + formatMoney(totals['money out']) + ' · Fees ' + formatMoney(totals.fees);
            return category.trim() ? <SheetAction key={category} icon="category" label={category} hint={hint}
              onPress={() => onCategory(category)} /> : <FeedbackNotice key={category} title="Uncategorised" message={hint} tone="info" />;
          })}
          {!categories.length ? <EmptyState icon="chart" compact title="No reportable movement by category" /> : null}
        </>}
      </View>
    </LoadBoundary>
    {!selected && showSummaryPicker ? <BottomSheet visible title="Choose summary" onClose={() => setShowSummaryPicker(false)}>
      {summaries.map(({ name }) => <SelectablePanel key={name} label={name} selected={aggregate?.name === name}
        onPress={() => { setAggregateLabel(name); setShowSummaryPicker(false); }} />)}
    </BottomSheet> : null}
  </Screen>;
}
