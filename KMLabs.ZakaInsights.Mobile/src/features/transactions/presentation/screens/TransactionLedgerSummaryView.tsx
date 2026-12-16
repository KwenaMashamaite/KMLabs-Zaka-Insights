import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useCallback, useMemo, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SelectField } from '../../../../shared/components/SelectField';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionFilterState, TransactionSummary } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { formatMoney, formatTransactionPeriod } from '../../viewmodels/transactionFormatting';
import { ledgerSummary } from '../../viewmodels/transactionLedgerPresentation';
import { loadTransactionLedger } from '../../viewmodels/loadTransactionLedger';

import type { LedgerGraphKind } from '../../models/LedgerGraphKind';
import { ledgerGraphSeries } from '../../viewmodels/ledgerGraphSeries';
import { LedgerGraph } from '../components/LedgerGraph';

const graphs: Array<{ key: LedgerGraphKind; label: string }> = [
  { key: 'cash', label: 'Cash flow' }, { key: 'income', label: 'Money in by category' },
  { key: 'spending', label: 'Money out by category' }, { key: 'fees', label: 'Fees by category' },
  { key: 'net', label: 'Net movement' }, { key: 'daily', label: 'Daily spend' },
  { key: 'balance', label: 'Comparable balance' }, { key: 'volume', label: 'Transaction volume' },
  { key: 'average', label: 'Average transaction value' },
];

const monthLabel = new Intl.DateTimeFormat('en-ZA', { month: 'short', year: 'numeric', timeZone: 'UTC' });
const dayLabel = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', timeZone: 'UTC' });

interface TransactionLedgerSummaryViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Summary'>;
  filter: TransactionFilterState;
  summaries: TransactionSummary[];
  searchActive: boolean;
}

export function TransactionLedgerSummaryView({ client, navigation, filter, summaries, searchActive }: TransactionLedgerSummaryViewProps) {
  const { colors } = useAppTheme();
  const [graph, setGraph] = useState<LedgerGraphKind>();
  const [picker, setPicker] = useState(false);
  const [display, setDisplay] = useState<'line' | 'bar'>('line');
  const load = useCallback(async (signal: AbortSignal) => {
    const result = await loadTransactionLedger(client, filter, filter, signal, undefined);
    return result;
  }, [client, filter]);
  const { refresh, ...snapshot } = useLoadBoundary(JSON.stringify(filter), load);
  const refreshControl = useLoadRefreshControl(snapshot.activity === 'initial' ? 'refresh' : snapshot.activity, () => void refresh());
  const currentSummaries = snapshot.data?.summaries ?? summaries;
  const state = { ...snapshot, data: currentSummaries };
  const points = useMemo(() => graph && snapshot.data ? ledgerGraphSeries(graph, snapshot.data.transactions, snapshot.data.summaries) : [], [graph, snapshot.data]);
  const graphTitle = graphs.find(({ key }) => key === graph)?.label ?? '';
  const isCategory = graph === 'income' || graph === 'spending' || graph === 'fees';
  const potentiallyLine = graph === 'net' || graph === 'daily' || graph === 'balance';
  const graphSelector = <BottomSheet visible={picker} title="Choose a graph" onClose={() => setPicker(false)}
    footer={<ActionButton label="Close" variant="secondary" onPress={() => setPicker(false)} />}>
    {graphs.map(({ key, label }) => <SheetAction key={key} icon="chart" label={label}
      onPress={() => { setGraph(key); setPicker(false); }} />)}
  </BottomSheet>;
  const moneyOut = ledgerSummary(currentSummaries, 'out');
  const categories = [...(moneyOut?.items ?? [])].sort((a, b) => Math.abs(b.amount) - Math.abs(a.amount)).slice(0, 3);

  if (graph) return (
    <Screen backdrop="home" header={<ScreenHeader title="Transaction insights" description="Visualise the transactions that match your filters." subtitle={formatTransactionPeriod(filter, true) + ' · Active ledger filters'}
      onBack={() => setGraph(undefined)} />} refreshControl={refreshControl}
      footer={<ActionButton label="Back to summary" onPress={() => setGraph(undefined)} />}>
      <View style={styles.content}>
        <SelectField label="Graph" value={graphTitle} expanded={picker} onPress={() => setPicker(true)} />
        {potentiallyLine ? <SegmentedTabs label="Chart view" value={display} onChange={setDisplay}
          options={[{ value: 'line', label: 'Line' }, { value: 'bar', label: 'Bars' }]} /> : null}
        {searchActive ? <Text style={[typography.caption, { color: colors.muted }]}>Description search applies to the ledger list.</Text> : null}
        <LoadBoundary state={snapshot} empty={!points.length} loadingLabel="Loading chart data"
          failureTitle="Couldn’t load chart data" emptyTitle="No chart data"
          emptyMessage={graph === 'balance' ? 'No comparable imported balances are available for this period.' : 'The current ledger filters do not contain data for this chart.'}
          emptyActionLabel="Choose a graph" onEmptyAction={() => setPicker(true)} onRetry={() => void refresh()}>
          {points.length ? <LedgerGraph title={graphTitle} points={points}
            note={graph === 'balance' ? 'Uses the latest imported balance per account in months with comparable account coverage.' : undefined}
            valueLabel={graph === 'volume' ? (value) => new Intl.NumberFormat('en-ZA').format(value) : formatMoney}
            pointLabel={isCategory ? (value) => value : (value) => graph === 'daily'
              ? dayLabel.format(new Date(value + 'T12:00:00Z'))
              : monthLabel.format(new Date(value + '-01T12:00:00Z'))}
            seriesLabels={graph === 'cash' ? ['Money in', 'Money out'] : undefined}
            interval={isCategory ? undefined : graph === 'daily' ? 'day' : 'month'} count={graph === 'volume'}
            line={potentiallyLine && display === 'line'} /> : null}
        </LoadBoundary>
      </View>
      {picker ? graphSelector : null}
    </Screen>
  );

  return (
    <Screen backdrop="home" header={<ScreenHeader title="Summary" description="Review totals and breakdowns for the filtered transactions." subtitle={formatTransactionPeriod(filter, true) + ' · Active ledger filters'} onBack={() => navigation.goBack()} />} refreshControl={refreshControl}>
      <View style={styles.content}>
        <ActionButton label="Choose a graph" icon="chart" variant="secondary" onPress={() => setPicker(true)} />
        <Text style={[typography.caption, { color: colors.muted }]}>Agent insights are not available in this view.</Text>
      </View>
      <LoadBoundary state={state} empty={currentSummaries.length === 0}
        loadingLabel="Loading summary" failureTitle="Couldn’t load summary"
        emptyTitle="No summary available" emptyMessage="Choose a period with imported transactions to see its summary."
        onRetry={() => void refresh()} refreshingLabel="Refreshing summary…">
        <View style={styles.content}>
          {searchActive ? <Text style={[typography.caption, { color: colors.muted }]}>Description search applies to the ledger list.</Text> : null}
          {(['in', 'out', 'fees'] as const).map((key) => {
            const summary = ledgerSummary(currentSummaries, key);
            const label = key === 'in' ? 'Money in' : key === 'out' ? 'Money out' : 'Fees';
            return (
              <Panel key={key} style={styles.total}>
                <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
                <Text style={[styles.value, { color: key === 'in' ? colors.positive : colors.text }]}>{formatMoney(summary?.total)}</Text>
              </Panel>
            );
          })}
          {categories.length > 0 ? (
            <Panel style={styles.categories}>
              <Text accessibilityRole="header" style={[styles.heading, { color: colors.text }]}>Top spending categories</Text>
              {categories.map((item, index) => (
                <View key={item.name + index} style={[styles.category, { borderColor: colors.softBorder }]}>
                  <Text style={[styles.categoryName, { color: colors.text }]}>{item.name || 'Uncategorised'}</Text>
                  <Text style={[styles.categoryValue, { color: colors.text }]}>{formatMoney(item.amount)}</Text>
                </View>
              ))}
            </Panel>
          ) : null}
        </View>
      </LoadBoundary>
      {picker ? graphSelector : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.md },
  total: { gap: spacing.xs },
  value: { ...typography.bodyLarge },
  categories: { gap: spacing.sm },
  heading: { ...typography.contentHeading },
  category: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  categoryName: { ...typography.body, flex: 1 },
  categoryValue: { ...typography.contentHeading },
});