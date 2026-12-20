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
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionFilterState, TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionActionSheet } from '../../viewmodels/useTransactionActionSheet';
import { useTransactionLedgerViewModel } from '../../viewmodels/useTransactionLedgerViewModel';
import { formatTransactionPeriod } from '../../viewmodels/transactionFormatting';
import { hasSingleAccountScope } from '../../viewmodels/transactionFilterDraft';
import { groupLedgerByDate, ledgerDateLabel, ledgerRowKey, ledgerSortLabel } from '../../viewmodels/transactionLedgerPresentation';
import { TransactionChangeKind, useTransactionChangeListener } from '../TransactionChanges';
import { TransactionActionSheet } from '../components/TransactionActionSheet';
import { LedgerTransactionRow } from '../components/LedgerTransactionRow';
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
  const sheet = useTransactionActionSheet(viewModel.transactions);
  const { finishAction } = sheet;
  const [sortOpen, setSortOpen] = useState(false);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const handleChange = useCallback((transaction: TransactionRecord, kind: TransactionChangeKind) => {
    finishAction();
    viewModel.updateTransaction(transaction);
    if (kind === 'category') {
      void viewModel.refresh();
    }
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
  const openUploads = () => {
    navigation.getParent<BottomTabNavigationProp<MainTabParamList>>()?.navigate('More', { screen: 'Uploads' });
  };

  return (
    <Screen edges={['top', 'right', 'left']} backdrop="home" scroll={false} contentStyle={local.listFrame}
      header={
        <ScreenHeader title="Transactions" description="Review and manage your imported transactions."
          subtitle={viewModel.state.data ? viewModel.visibleTransactions.length + ' entries · ' + formatTransactionPeriod(viewModel.filter) : formatTransactionPeriod(viewModel.filter)}
        />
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
            <LedgerTransactionRow transaction={item} showBalance={singleAccount} showDate={!byDate}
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
            <SearchActionToolbar onInteraction={recordInteraction}
              search={<SearchField appearance="embedded" accessibilityLabel="Search descriptions"
                onChangeText={viewModel.setSearch} placeholder="Search descriptions" value={viewModel.search} />}
              actions={[
                { id: 'filters', label: 'Filters',
                  renderIcon: (color, size) => <ControlIcon name="filter" color={color} size={size} />,
                  onPress: () => setFiltersOpen(true) },
                { id: 'sort', label: 'Sort',
                  renderIcon: (color, size) => <ControlIcon name="sort" color={color} size={size} />,
                  disabled: !viewModel.state.data, onPress: () => setSortOpen(true) },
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
            <View style={local.period}>
              <Text style={[local.month, { color: colors.text }]}>{formatTransactionPeriod(viewModel.filter, true)}</Text>
              {!byDate ? <Text style={[typography.caption, { color: colors.muted }]}>{ledgerSortLabel(viewModel.filter.sort)}</Text> : null}
            </View>
            {sections.length > 0 && viewModel.state.failure ? (
              <ErrorNotice error={viewModel.state.failure} title="Couldn’t refresh transactions" retained
                busy={viewModel.state.activity !== 'idle'} onRetry={() => void viewModel.refresh()} />
            ) : null}
          </View>
        }
        ListEmptyComponent={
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
        ListFooterComponent={viewModel.state.data && sections.length > 0 ? (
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
  period: { flexDirection: 'row', alignItems: 'baseline', flexWrap: 'wrap', flexShrink: 1, gap: spacing.sm },
  month: { ...typography.body, fontWeight: '800' },
  date: { ...typography.compactLabel, marginTop: spacing.sm, marginBottom: spacing.sm },
  row: { marginBottom: spacing.sm },
  footer: { ...typography.caption, textAlign: 'center', marginTop: spacing.md },
});
