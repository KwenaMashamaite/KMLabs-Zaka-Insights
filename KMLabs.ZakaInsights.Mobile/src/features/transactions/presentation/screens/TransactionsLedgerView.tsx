import { SearchActionToolbar } from 'kmlabs.components.reactnative';
import { useCallback, useState } from 'react';
import { BottomTabNavigationProp } from '@react-navigation/bottom-tabs';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useMemo } from 'react';
import { SectionList, StyleSheet, Text, View } from 'react-native';
import { MainTabParamList } from '../../../../application/navigation/navigationTypes';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SearchField } from '../../../../shared/components/SearchField';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { ErrorNotice } from '../../../../shared/feedback/ErrorNotice';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionFilterState, TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionActionSheet } from '../../viewmodels/useTransactionActionSheet';
import { useTransactionLedgerViewModel } from '../../viewmodels/useTransactionLedgerViewModel';
import { numberTransferMatches, transferMatchNumber } from '../../viewmodels/transferMatchPresentation';
import { formatTransactionPeriod, latestStatementMonth } from '../../viewmodels/transactionFormatting';
import { hasSingleAccountScope, resetTransactionFilter, transactionFilterActivity } from '../../viewmodels/transactionFilterDraft';
import { groupLedgerByDate, ledgerDateLabel, ledgerRowKey, ledgerSortAccessibilityLabel, ledgerSortLabel } from '../../viewmodels/transactionLedgerPresentation';
import { useTransactionChangeListener } from '../TransactionChanges';
import { TransactionActionSheet } from '../components/TransactionActionSheet';
import { LedgerTransactionRow } from '../components/LedgerTransactionRow';
import { TransactionFilteredEmptyState } from '../components/TransactionFilteredEmptyState';
import { TransactionScopeView } from './TransactionFiltersView';
import { TransactionSortSheet } from '../components/TransactionSortSheet';
import { TransactionTabs } from '../components/TransactionTabs';
import { createTransactionStyles } from '../transactionStyles';

interface TransactionsLedgerViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Ledger'>;
  filter?: TransactionFilterState;
  routeKey: string;
}

export function TransactionsLedgerView({ client, navigation, filter, routeKey }: TransactionsLedgerViewProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const styles = createTransactionStyles(colors);
  const viewModel = useTransactionLedgerViewModel(client, filter);
  const matchNumbers = useMemo(() => numberTransferMatches(viewModel.transactions), [viewModel.transactions]);
  const sheet = useTransactionActionSheet(viewModel.transactions);
  const { finishAction } = sheet;
  const [sortOpen, setSortOpen] = useState(false);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const handleChange = useCallback((transaction: TransactionRecord) => {
    finishAction();
    viewModel.updateTransaction(transaction);
    // Edit responses contain the updated row, not its query-level transfer match.
    void viewModel.refresh();
  }, [finishAction, viewModel.refresh, viewModel.updateTransaction]);
  const refreshAfterWrite = useCallback(() => {
    finishAction();
    void viewModel.refresh();
  }, [finishAction, viewModel.refresh]);
  useTransactionChangeListener(routeKey, handleChange, refreshAfterWrite);
  const refreshControl = useLoadRefreshControl(viewModel.state.activity, () => void viewModel.refresh());
  const byDate = viewModel.filter.sort.sortBy === 1;
  const sections = useMemo(() => byDate ? groupLedgerByDate(viewModel.visibleTransactions) :
    viewModel.visibleTransactions.length ? [{ date: '', data: viewModel.visibleTransactions }] : [], [byDate, viewModel.visibleTransactions]);
  const singleAccount = hasSingleAccountScope(viewModel.accounts, viewModel.filter);
  const searching = Boolean(viewModel.search.trim());
  const noAccounts = viewModel.state.data !== undefined && viewModel.accounts.length === 0;
  const defaultMonth = latestStatementMonth(viewModel.accounts) ?? viewModel.filter.month;
  const activeFilters = transactionFilterActivity(viewModel.filter, defaultMonth).total;
  const openFilters = () => setFiltersOpen(true);
  const resetFilters = () => {
    if (!activeFilters || !viewModel.state.data) return;
    navigation.setParams({ filter: resetTransactionFilter(viewModel.filter, defaultMonth, viewModel.accounts) });
  };
  const openUploads = () => {
    navigation.getParent<BottomTabNavigationProp<MainTabParamList>>()?.navigate('More', { screen: 'Uploads' });
  };

  return (
    <Screen edges={['top', 'right', 'left']} backdrop="home" scroll={false} contentStyle={local.listFrame}
      header={
        <ScreenHeader title="Transactions" description="Review and manage your imported transactions." />
      }>
      <SectionList<TransactionRecord, { date: string; data: TransactionRecord[] }>
        sections={sections}
        maintainVisibleContentPosition={{ minIndexForVisible: 0 }}
        keyExtractor={ledgerRowKey}
        stickySectionHeadersEnabled={false}
        alwaysBounceVertical
        overScrollMode="always"
        keyboardShouldPersistTaps="handled"
        showsVerticalScrollIndicator={false}
        refreshControl={refreshControl}
        contentContainerStyle={local.content}
        renderSectionHeader={({ section }) => (
          section.date ? <Text accessibilityRole="header" style={[local.date, { color: colors.muted }]}>{ledgerDateLabel(section.date)}</Text> : null
        )}
        renderItem={({ item }) => (
          <View style={local.row}>
            <LedgerTransactionRow transaction={item} matchNumber={transferMatchNumber(item, matchNumbers)} showBalance={singleAccount} showDate={!byDate} compactSortMetadata={!byDate}
              rowRef={(row) => { sheet.registerRow(ledgerRowKey(item), row); }}
              onPress={() => sheet.open(item)}
            />
          </View>
        )}
        ListHeaderComponent={
          <View style={local.header}>
            <TransactionTabs active="transactions" onChange={(tab) => {
              if (tab === 'categories') {
                navigation.replace('DerivedCategories');
              } else if (tab === 'transfers') {
                navigation.navigate('TransferRules');
              }
            }} />
            <View style={local.periodBlock}>
              <View style={local.period}>
                <Text style={[local.month, { color: colors.text }]}>{formatTransactionPeriod(viewModel.filter, true)}</Text>
                {viewModel.state.data ? <Text style={[typography.caption, local.count, { color: colors.muted }]}>{viewModel.visibleTransactions.length + (viewModel.visibleTransactions.length === 1 ? ' transaction' : ' transactions')}</Text> : null}
              </View>
            </View>
            <SearchActionToolbar onInteraction={recordInteraction}
              search={<SearchField appearance="embedded" accessibilityLabel="Search descriptions"
                onChangeText={viewModel.setSearch} placeholder="Search descriptions" value={viewModel.search} />}
              actions={[
                { id: 'filters', label: activeFilters ? 'Filters · ' + activeFilters : 'Filters',
                  accessibilityLabel: activeFilters ? 'Filters, ' + activeFilters + ' active' : 'Filters',
                  renderIcon: (color, size) => activeFilters ? <View style={[local.activeFilterIcon,
                    { backgroundColor: colors.informationSurface, borderColor: colors.feedback.info.border }]}>
                    <ControlIcon name="filter" color={colors.informationText} size={size} />
                  </View> : <ControlIcon name="filter" color={color} size={size} />,
                  onPress: openFilters },
                { id: 'sort', label: ledgerSortLabel(viewModel.filter.sort), accessibilityLabel: ledgerSortAccessibilityLabel(viewModel.filter.sort),
                  renderIcon: (color, size) => <ControlIcon name="sort" color={color} size={size} />,
                  disabled: !viewModel.state.data, onPress: () => setSortOpen(true) },
                { id: 'reset-filters', label: 'Reset', accessibilityLabel: 'Reset filters',
                  renderIcon: (color, size) => <ControlIcon name="undo" color={color} size={size} />,
                  disabled: !viewModel.state.data || !activeFilters, onPress: resetFilters },
                { id: 'summary', label: 'Summary',
                  renderIcon: (color, size) => <ControlIcon name="chart" color={color} size={size} />,
                  disabled: !viewModel.state.data, onPress: () => navigation.navigate('Summary', {
                    filter: viewModel.filter, summaries: viewModel.summaries, searchActive: searching,
                  }) },
                { id: 'names', label: 'Names', accessibilityLabel: 'Transaction names',
                  renderIcon: (color, size) => <ControlIcon name="edit" color={color} size={size} />,
                  onPress: () => navigation.navigate('TransactionNames', { originRouteKey: routeKey }) },
              ]}
            />
            {sections.length > 0 && viewModel.state.failure ? (
              <ErrorNotice error={viewModel.state.failure} title="Couldn’t refresh transactions" retained
                busy={viewModel.state.activity !== 'idle'} onRetry={() => void viewModel.refresh()} />
            ) : null}
          </View>
        }
        ListEmptyComponent={
          viewModel.state.data && !viewModel.state.failure && !noAccounts && activeFilters > 0
            ? <TransactionFilteredEmptyState onEditFilters={openFilters} /> :
          <LoadBoundary state={viewModel.state} empty
            loadingLabel="Loading transactions" failureTitle="Couldn’t load transactions"
            emptyTitle={searching ? 'No matching transactions' : noAccounts ? 'No transactions yet' : 'No transactions for this period'}
            emptyMessage={searching ? 'Try another description or clear your search.' : noAccounts ? 'Import a bank statement to see your transactions here.' : 'Try a different period or adjust your filters.'}
            emptyActionLabel={searching ? 'Clear search' : noAccounts ? 'Go to Uploads' : undefined}
            onEmptyAction={searching ? () => viewModel.setSearch('') : noAccounts ? openUploads : undefined}
            onRetry={() => void viewModel.refresh()}>
            <View />
          </LoadBoundary>
        }
        ListFooterComponent={viewModel.state.data && sections.length > 0 && searching && viewModel.visibleTransactions.length !== viewModel.transactions.length ? (
          <Text style={[local.footer, { color: colors.muted }]}>
            {viewModel.visibleTransactions.length} of {viewModel.transactions.length} transactions shown
          </Text>
        ) : null}
      />
      {filtersOpen ? <TransactionScopeView presentation="sheet" client={client} filter={viewModel.filter} ledgerSearch={viewModel.search}
        onCancel={() => setFiltersOpen(false)} onApply={(next) => { setFiltersOpen(false); navigation.setParams({ filter: next }); }} /> : null}
      {sortOpen ? <TransactionSortSheet sort={viewModel.filter.sort} singleAccount={singleAccount}
        onClose={() => setSortOpen(false)} onConfirm={(sort) => { viewModel.setSort(sort); setSortOpen(false); }} /> : null}
      {sheet.transaction ? (
        <TransactionActionSheet key={ledgerRowKey(sheet.transaction)} client={client} transaction={sheet.transaction} visible={sheet.visible}
          onClose={() => sheet.close()}
          onNavigate={(route, transaction, split) => sheet.launch(() => {
            if (route === 'Split') {
              navigation.navigate(route, { transaction, originRouteKey: routeKey, split });
            } else if (route === 'EditName' || route === 'EditDescription' || route === 'ChangeCategory') {
              navigation.navigate(route, { transaction, originRouteKey: routeKey });
            } else {
              navigation.navigate(route, { transaction });
            }
          })}
          onUpdated={(updated) => {
            if (updated) {
              viewModel.updateTransaction(updated);
            }
            void viewModel.refresh();
          }} />
      ) : null}
    </Screen>
  );
}

const local = StyleSheet.create({
  listFrame: { paddingBottom: 0 },
  content: { flexGrow: 1, paddingBottom: spacing.xxl },
  header: { gap: spacing.lg, paddingBottom: spacing.md },
  periodBlock: { gap: spacing.xs },
  period: { flexDirection: 'row', alignItems: 'baseline', justifyContent: 'space-between', flexWrap: 'wrap', gap: spacing.sm },
  count: { textAlign: 'right', flexShrink: 1 },
  activeFilterIcon: { borderWidth: 1, borderRadius: radius.sm, padding: 3 },
  month: { ...typography.body, fontWeight: '800' },
  date: { ...typography.compactLabel, marginTop: spacing.sm, marginBottom: spacing.sm },
  row: { marginBottom: spacing.sm },
  footer: { ...typography.caption, textAlign: 'center', marginTop: spacing.md },
});
