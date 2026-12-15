import { BottomTabNavigationProp } from '@react-navigation/bottom-tabs';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Text, View } from 'react-native';
import { MainTabParamList } from '../../../../application/navigation/navigationTypes';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SearchField } from '../../../../shared/components/SearchField';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionFilterState } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionLedgerViewModel } from '../../viewmodels/useTransactionLedgerViewModel';
import { dateLabel, formatMonth, formatMonthRange, groupByDate } from '../../viewmodels/transactionFormatting';
import { TransactionRow } from '../components/TransactionRow';
import { TransactionSummaryCards } from '../components/TransactionSummaryCards';
import { TransactionTabs } from '../components/TransactionTabs';
import { createTransactionStyles } from '../transactionStyles';

interface TransactionsLedgerViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Ledger'>;
  filter?: TransactionFilterState;
}

export function TransactionsLedgerView({ client, navigation, filter }: TransactionsLedgerViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useTransactionLedgerViewModel(client, filter);
  const refreshControl = useLoadRefreshControl(viewModel.state.activity, () => void viewModel.refresh());
  const groupedTransactions = groupByDate(viewModel.visibleTransactions);
  const searching = Boolean(viewModel.search.trim());
  const noAccounts = viewModel.accounts.length === 0;
  const openUploads = () => {
    navigation.getParent<BottomTabNavigationProp<MainTabParamList>>()?.navigate('More', { screen: 'Uploads' });
  };

  return (
    <Screen
      edges={['top', 'right', 'left']}
      header={
        <ScreenHeader
          title="Transactions"
          subtitle={viewModel.state.data
            ? `${viewModel.visibleTransactions.length} entries · ${formatMonthRange(viewModel.filter.month)}`
            : formatMonthRange(viewModel.filter.month)}
          titleAction={<ActionButton label="Filters" variant="secondary" onPress={() => navigation.navigate('Filters', { filter: viewModel.filter })} />}
        />
      }
      refreshControl={refreshControl}
    >
      <View style={styles.section}>
        <TransactionTabs sharedControls styles={styles} active="transactions" onChange={(tab) => {
          if (tab === 'categories') {
            navigation.replace('DerivedCategories');
          } else if (tab === 'overrides') {
            navigation.replace('FutureOverrides');
          }
        }} />
      </View>
      <View style={styles.section}>
        <SearchField accessibilityLabel="Search descriptions" onChangeText={viewModel.setSearch} placeholder="Search descriptions" value={viewModel.search} />
      </View>
      <View style={[styles.sectionHeader, { marginTop: 20 }]}>
        <Text style={styles.sectionTitle}>{formatMonth(viewModel.filter.month)}</Text>
        <Text style={styles.sectionCaption}>Date ↓</Text>
      </View>
      <LoadBoundary
        empty={groupedTransactions.length === 0}
        emptyActionLabel={searching ? 'Clear search' : noAccounts ? 'Go to Uploads' : undefined}
        emptyMessage={searching ? 'Try another description.' : noAccounts ? 'Import a bank statement to see your transactions here.' : 'Imported transactions matching this month and filter will appear here.'}
        emptyTitle={searching ? 'No matching transactions' : noAccounts ? 'No transactions yet' : 'No transactions for this period'}
        failureTitle="Couldn’t load transactions"
        loadingLabel="Loading transactions"
        onEmptyAction={searching ? () => viewModel.setSearch('') : noAccounts ? openUploads : undefined}
        onRetry={() => void viewModel.refresh()}
        refreshingLabel="Refreshing transactions…"
        state={viewModel.state}
      >
        {groupedTransactions.map((group) => (
          <View key={group.date} style={{ marginBottom: 8 }}>
            <Text style={styles.dateHeading}>{dateLabel(group.date)}</Text>
            {group.items.map((transaction) => (
              <TransactionRow
                key={`${transaction.provider}-${transaction.id}`}
                onPress={() => navigation.navigate('Actions', { transaction })}
                onSplit={() => navigation.navigate('Split', { transaction })}
                styles={styles}
                transaction={transaction}
              />
            ))}
          </View>
        ))}
        <Text style={[styles.sectionCaption, { textAlign: 'center' }]}>
          {viewModel.visibleTransactions.length} of {viewModel.transactions.length} {formatMonth(viewModel.filter.month)} transactions shown
        </Text>
        <View style={styles.section}>
          <Text style={styles.sectionTitle}>Summary</Text>
          <View style={{ marginTop: 11 }}><TransactionSummaryCards sharedPanels styles={styles} summaries={viewModel.summaries} /></View>
        </View>
      </LoadBoundary>
    </Screen>
  );
}
