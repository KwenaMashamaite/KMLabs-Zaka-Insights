import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SearchField } from '../../../../shared/components/SearchField';
import { TransactionFilterState } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionLedgerViewModel } from '../../viewmodels/useTransactionLedgerViewModel';
import { dateLabel, formatMonth, formatMonthRange, groupByDate } from '../../viewmodels/transactionFormatting';
import { TransactionRow } from '../components/TransactionRow';
import { TransactionState } from '../components/TransactionState';
import { TransactionSummaryCards } from '../components/TransactionSummaryCards';
import { TransactionTabs } from '../components/TransactionTabs';
import { createTransactionStyles } from '../transactionStyles';
import { useAppTheme } from '../../../../theme/AppThemeProvider';

interface TransactionsLedgerViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Ledger'>;
  filter?: TransactionFilterState;
}

export function TransactionsLedgerView({ client, navigation, filter }: TransactionsLedgerViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useTransactionLedgerViewModel(client, filter);
  const groupedTransactions = groupByDate(viewModel.visibleTransactions);

  return <Screen
    edges={['top', 'right', 'left']}
    header={<ScreenHeader
      title="Transactions"
      subtitle={`${viewModel.visibleTransactions.length} entries · ${formatMonthRange(viewModel.filter.month)}`}
      titleAction={<ActionButton label="Filters" variant="secondary" onPress={() => navigation.navigate('Filters', { filter: viewModel.filter })} />}
    />}
  >
    <View style={styles.section}><TransactionTabs sharedControls styles={styles} active="transactions" onChange={(tab) => { if (tab === 'categories') navigation.replace('DerivedCategories'); if (tab === 'overrides') navigation.replace('FutureOverrides'); }} /></View>
    <View style={styles.section}><SearchField accessibilityLabel="Search descriptions" onChangeText={viewModel.setSearch} placeholder="Search descriptions" value={viewModel.search} /></View>
    <View style={[styles.sectionHeader, { marginTop: 20 }]}><Text style={styles.sectionTitle}>{formatMonth(viewModel.filter.month)}</Text><Text style={styles.sectionCaption}>Date ↓</Text></View>
    {viewModel.isLoading || viewModel.error || groupedTransactions.length === 0 ? <TransactionState emptyTitle="No transactions for this period" emptyCopy="Imported transactions matching this month and filter will appear here." error={viewModel.error} isLoading={viewModel.isLoading} onRetry={viewModel.refresh} styles={styles} /> : groupedTransactions.map((group) => <View key={group.date} style={{ marginBottom: 8 }}><Text style={styles.dateHeading}>{dateLabel(group.date)}</Text>{group.items.map((transaction) => <TransactionRow key={`${transaction.provider}-${transaction.id}`} onPress={() => navigation.navigate('Actions', { transaction })} onSplit={() => navigation.navigate('Split', { transaction })} styles={styles} transaction={transaction} />)}</View>)}
    {!viewModel.isLoading && !viewModel.error ? <Text style={[styles.sectionCaption, { marginTop: 14, textAlign: 'center' }]}>{viewModel.visibleTransactions.length} of {viewModel.transactions.length} {formatMonth(viewModel.filter.month)} transactions shown</Text> : null}
    <View style={styles.section}><Text style={styles.sectionTitle}>Summary</Text><View style={{ marginTop: 11 }}><TransactionSummaryCards sharedPanels styles={styles} summaries={viewModel.summaries} /></View></View>
  </Screen>;
}
