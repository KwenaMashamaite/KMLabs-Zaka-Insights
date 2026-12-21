import { useFocusEffect } from '@react-navigation/native';
import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Icon } from 'kmlabs.components.reactnative';
import { useCallback, useMemo, useState } from 'react';
import { BackHandler, Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { AppArtwork, type AppArtworkName } from '../../../../shared/components/AppArtwork';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { EmptyState } from '../../../../shared/feedback/EmptyState';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { LedgerGraphKind } from '../../models/LedgerGraphKind';
import type { TransactionFilterState, TransactionSummary } from '../../models/TransactionApiTypes';
import type { TransactionStackParamList } from '../../models/TransactionNavigation';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { ledgerGraphSeries } from '../../viewmodels/ledgerGraphSeries';
import { loadTransactionLedger } from '../../viewmodels/loadTransactionLedger';
import { formatTransactionPeriod } from '../../viewmodels/transactionFormatting';
import { summaryTotals } from '../../viewmodels/transactionSummaryPresentation';
import { LedgerGraph } from '../components/LedgerGraph';
import { LedgerCategoryCard, LedgerFlowCard } from '../components/LedgerSummaryCards';

const graphs = [
  { key: 'cash', label: 'Cash flow', description: 'Compare money in and money out.', artwork: 'wallet' },
  { key: 'income', label: 'Money in by category', description: 'See where your money comes from.', artwork: 'moneyIn' },
  { key: 'spending', label: 'Money out by category', description: 'See where your money goes.', artwork: 'moneyOut' },
  { key: 'fees', label: 'Fees by category', description: 'See which categories carry fees.', artwork: 'bankFees' },
  { key: 'net', label: 'Net movement', description: 'Money in minus money out each month.', artwork: 'chart' },
  { key: 'daily', label: 'Daily spend', description: 'Daily money out, including fees.', artwork: 'calendar' },
  { key: 'balance', label: 'Comparable balance', description: 'Track the same accounts over time.', artwork: 'balance' },
  { key: 'volume', label: 'Transaction volume', description: 'Count transactions by month.', artwork: 'transactions' },
  { key: 'average', label: 'Average transaction value', description: 'Average amount per transaction.', artwork: 'receipt' },
] as const satisfies readonly { key: LedgerGraphKind; label: string; description: string; artwork: AppArtworkName }[];

interface TransactionLedgerSummaryViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Summary'>;
  filter: TransactionFilterState;
  summaries: TransactionSummary[];
  searchActive: boolean;
}

export function TransactionLedgerSummaryView({ client, navigation, filter, summaries, searchActive }: TransactionLedgerSummaryViewProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const [graph, setGraph] = useState<LedgerGraphKind>();
  const [picker, setPicker] = useState(false);
  const [displays, setDisplays] = useState<Partial<Record<LedgerGraphKind, 'line' | 'bar'>>>({});
  useFocusEffect(useCallback(() => {
    if (!graph || picker) return;
    const subscription = BackHandler.addEventListener('hardwareBackPress', () => { setGraph(undefined); return true; });
    return () => subscription.remove();
  }, [graph, picker]));

  const load = useCallback((signal: AbortSignal) => loadTransactionLedger(client, filter, filter, signal, undefined), [client, filter]);
  const { refresh, ...snapshot } = useLoadBoundary(JSON.stringify(filter), load);
  const refreshControl = useLoadRefreshControl(snapshot.activity === 'initial' ? 'refresh' : snapshot.activity, () => void refresh());
  const currentSummaries = snapshot.data?.summaries ?? summaries;
  const overviewState = { ...snapshot, data: (snapshot.data || summaries.length > 0) ? currentSummaries : undefined };
  const points = useMemo(() => graph ? ledgerGraphSeries(graph, snapshot.data?.transactions ?? [], currentSummaries) : [],
    [graph, snapshot.data?.transactions, currentSummaries]);
  const topSpending = useMemo(() => ledgerGraphSeries('spending', [], currentSummaries).slice(0, 3), [currentSummaries]);
  const totals = summaryTotals(currentSummaries);
  const selected = graphs.find(({ key }) => key === graph);
  const isCategory = graph === 'income' || graph === 'spending' || graph === 'fees';
  const singleMonth = (filter.fromDate?.slice(0, 7) ?? filter.month) === (filter.toDate?.slice(0, 7) ?? filter.month);
  const showCashOverview = graph === 'cash' && singleMonth && currentSummaries.length > 0 && (totals.income !== null || totals.spending !== null);
  const waitingForTrend = graph !== undefined && !isCategory && !showCashOverview;
  const graphState = waitingForTrend ? { ...snapshot, data: snapshot.data ? currentSummaries : undefined } : overviewState;
  const openPicker = () => { recordInteraction(); setPicker(true); };

  return <Screen key={graph ?? 'summary'} backdrop="home" header={<ScreenHeader title={graph ? 'Transaction insights' : 'Summary'}
    description={graph ? 'Explore the transactions that match your filters.' : 'See what came in, what went out and what you paid in fees.'}
    onBack={() => graph ? setGraph(undefined) : navigation.goBack()} />} refreshControl={refreshControl} contentStyle={styles.stack}>
    <View style={styles.context}>
      <View style={styles.contextItem}>
        <AppArtwork name="calendar" size={19} />
        <Text style={[typography.caption, styles.contextText, { color: colors.informationText }]}>{formatTransactionPeriod(filter, true)}</Text>
      </View>
      <View style={[styles.contextItem, styles.scope, { borderColor: colors.softBorder }]}>
        <Icon name="filter" size={16} color={colors.muted} />
        <Text style={[typography.caption, styles.contextText, { color: colors.muted }]}>Ledger filters applied</Text>
      </View>
    </View>
    <Pressable accessibilityRole="button" accessibilityLabel={selected ? `Choose a graph, ${selected.label}` : 'Choose a graph'}
      accessibilityState={{ expanded: picker }} onPress={openPicker} style={({ pressed }) => pressed && styles.pressed}>
      <Panel style={[styles.trigger, { backgroundColor: colors.informationSurface, borderColor: colors.feedback.info.border }]}>
        <AppArtwork name={selected?.artwork ?? 'chart'} size={31} />
        <Text style={[typography.contentHeading, styles.flex, { color: colors.text }]}>{selected?.label ?? 'Choose a graph'}</Text>
        <Icon name="chevronDown" size={21} color={colors.muted} />
      </Panel>
    </Pressable>
    {searchActive ? <Text style={[typography.caption, { color: colors.muted }]}>Description search applies to the ledger list.</Text> : null}
    {graph === undefined ? <LoadBoundary state={overviewState} empty={currentSummaries.length === 0}
      loadingLabel="Loading summary" failureTitle="Couldn’t load summary" emptyTitle="No summary available"
      emptyMessage="Choose a period with imported transactions to see its summary." onRetry={() => void refresh()}>
      <LedgerFlowCard summaries={currentSummaries} compact />
      {topSpending.length > 0 ? <LedgerCategoryCard kind="spending" points={topSpending} total={totals.spending}
        onViewAll={() => setGraph('spending')} /> : null}
    </LoadBoundary> : <LoadBoundary state={graphState} empty={false} loadingLabel="Loading chart data" failureTitle="Couldn’t load chart data"
      emptyTitle="No chart data" emptyMessage="No transactions match this chart." onRetry={() => void refresh()}>
      {showCashOverview ? <LedgerFlowCard summaries={currentSummaries} compact={false} />
        : points.length > 0 ? isCategory ? <LedgerCategoryCard kind={graph} points={points} total={totals[graph]} />
          : <LedgerGraph kind={graph} points={points} display={displays[graph] ?? 'line'}
            onDisplay={(value) => setDisplays((previous) => ({ ...previous, [graph]: value }))} />
        : graph === 'balance' ? <Panel style={styles.balanceEmpty}>
          <AppArtwork name="balance" size={50} />
          <Text accessibilityRole="header" style={[typography.contentHeading, styles.center, { color: colors.text }]}>No comparable balances</Text>
          <Text style={[typography.body, styles.center, { color: colors.muted }]}>No comparable balances are available for this period. Try filtering your transactions to one account.</Text>
          <ActionButton label="Choose another graph" icon="chart" onPress={openPicker} style={styles.wide} />
        </Panel> : <EmptyState title="No chart data" message="The current ledger filters don’t contain data for this chart."
          actionLabel="Choose another graph" onAction={openPicker} />}
    </LoadBoundary>}
    {picker ? <BottomSheet visible title="Choose a graph" onClose={() => setPicker(false)}>
      <View style={styles.options} accessibilityRole="radiogroup">
        {graphs.map(({ key, label, description, artwork }) => <Pressable key={key} accessibilityRole="radio"
          accessibilityLabel={label} accessibilityHint={description} accessibilityState={{ checked: graph === key }}
          onPress={() => { recordInteraction(); setGraph(key); setPicker(false); }} style={({ pressed }) => pressed && styles.pressed}>
          <Panel variant={graph === key ? 'selected' : 'default'} style={[styles.option, graph === key && {
            backgroundColor: colors.informationSurface, borderColor: colors.feedback.info.border,
          }]}>
            <AppArtwork name={artwork} size={31} />
            <View style={styles.flex}>
              <Text style={[typography.segment, { color: colors.text }]}>{label}</Text>
              <Text style={[typography.caption, { color: colors.muted }]}>{description}</Text>
            </View>
            <SelectionMark selected={graph === key} />
          </Panel>
        </Pressable>)}
      </View>
    </BottomSheet> : null}
  </Screen>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  context: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  contextItem: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, maxWidth: '100%' },
  contextText: { flexShrink: 1 },
  scope: { borderStartWidth: StyleSheet.hairlineWidth, paddingStart: spacing.sm },
  trigger: { flexDirection: 'row', alignItems: 'center', minHeight: 56, gap: spacing.md },
  flex: { flex: 1, minWidth: 0, gap: spacing.xs },
  options: { gap: spacing.sm },
  option: { flexDirection: 'row', alignItems: 'center', minHeight: 60, gap: spacing.sm },
  pressed: { opacity: 0.78 },
  balanceEmpty: { alignItems: 'center', gap: spacing.lg, paddingVertical: spacing.xl },
  center: { textAlign: 'center' },
  wide: { alignSelf: 'stretch' },
});
