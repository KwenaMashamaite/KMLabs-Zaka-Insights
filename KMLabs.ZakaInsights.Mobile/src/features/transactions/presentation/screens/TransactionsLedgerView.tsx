import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Text, TextInput, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionFilterState } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionLedgerViewModel } from '../../viewmodels/useTransactionLedgerViewModel';
import { dateLabel, formatMonth, formatMonthRange, groupByDate } from '../../viewmodels/transactionFormatting';
import { TransactionRow } from '../components/TransactionRow';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { TransactionState } from '../components/TransactionState';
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
  const groupedTransactions = groupByDate(viewModel.visibleTransactions);

  return <TransactionScreenLayout title="Transactions" subtitle={`${viewModel.visibleTransactions.length} entries · ${formatMonthRange(viewModel.filter.month)}`} headerAction={{ label: 'Filters', onPress: () => navigation.navigate('Filters', { filter: viewModel.filter }) }}>
    <View style={styles.section}><TransactionTabs styles={styles} active="transactions" onChange={(tab) => { if (tab === 'categories') navigation.replace('DerivedCategories'); if (tab === 'overrides') navigation.replace('FutureOverrides'); }} /></View>
    <View style={styles.section}><View style={styles.searchShell}><Text style={styles.searchGlyph}>⌕</Text><TextInput onChangeText={viewModel.setSearch} placeholder="Search descriptions" placeholderTextColor={colors.quiet} style={styles.searchInput} value={viewModel.search} /></View></View>
    <View style={[styles.sectionHeader, { marginTop: 20 }]}><Text style={styles.sectionTitle}>{formatMonth(viewModel.filter.month)}</Text><Text style={styles.sectionCaption}>Date ↓</Text></View>
    {viewModel.isLoading || viewModel.error || groupedTransactions.length === 0 ? <TransactionState emptyTitle="No transactions for this period" emptyCopy="Imported transactions matching this month and filter will appear here." error={viewModel.error} isLoading={viewModel.isLoading} onRetry={viewModel.refresh} styles={styles} /> : groupedTransactions.map((group) => <View key={group.date} style={{ marginBottom: 8 }}><Text style={styles.dateHeading}>{dateLabel(group.date)}</Text>{group.items.map((transaction) => <TransactionRow key={`${transaction.provider}-${transaction.id}`} onPress={() => navigation.navigate('Actions', { transaction })} onSplit={() => navigation.navigate('Split', { transaction })} styles={styles} transaction={transaction} />)}</View>)}
    {!viewModel.isLoading && !viewModel.error ? <Text style={[styles.sectionCaption, { marginTop: 14, textAlign: 'center' }]}>{viewModel.visibleTransactions.length} of {viewModel.transactions.length} {formatMonth(viewModel.filter.month)} transactions shown</Text> : null}
    <View style={styles.section}><Text style={styles.sectionTitle}>Summary</Text><View style={{ marginTop: 11 }}><TransactionSummaryCards styles={styles} summaries={viewModel.summaries} /></View></View>
  </TransactionScreenLayout>;
}
