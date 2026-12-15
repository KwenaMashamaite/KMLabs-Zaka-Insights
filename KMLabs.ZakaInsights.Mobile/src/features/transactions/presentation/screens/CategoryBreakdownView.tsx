import type { TransactionRecord } from '../../models/TransactionApiTypes';
import { useCallback } from 'react';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionActionSheet } from '../../viewmodels/useTransactionActionSheet';
import { ledgerRowKey } from '../../viewmodels/transactionLedgerPresentation';
import { useCategoryBreakdownViewModel } from '../../viewmodels/useCategoryBreakdownViewModel';
import { formatMoney, formatMonth } from '../../viewmodels/transactionFormatting';
import { TransactionChangeKind, useTransactionChangeListener } from '../TransactionChanges';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { TransactionActionSheet } from '../components/TransactionActionSheet';
import { TransactionRow } from '../components/TransactionRow';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { TransactionState } from '../components/TransactionState';
import { TransactionTabs } from '../components/TransactionTabs';
import { createTransactionStyles } from '../transactionStyles';

interface CategoryBreakdownViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'CategoryBreakdown'>;
  category: string;
  month: string;
  routeKey: string;
}

export function CategoryBreakdownView({ client, navigation, category, month, routeKey }: CategoryBreakdownViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useCategoryBreakdownViewModel(client, category, month);
  const sheet = useTransactionActionSheet();
  const handleChange = useCallback((transaction: TransactionRecord, kind: TransactionChangeKind) => {
    if (kind === 'category') {
      viewModel.reload();
    } else {
      viewModel.updateTransaction(transaction);
    }
  }, [viewModel.reload, viewModel.updateTransaction]);
  useTransactionChangeListener(routeKey, handleChange, viewModel.reload);
  return <TransactionScreenLayout title={category} subtitle={formatMonth(month)} onBack={() => navigation.goBack()} headerAction={{ label: '⋯', onPress: () => undefined }}>
    <View style={styles.section}><TransactionTabs styles={styles} active="categories" onChange={(tab) => { if (tab === 'transactions') navigation.replace('Ledger'); if (tab === 'overrides') navigation.replace('FutureOverrides'); }} /></View>
    <View style={styles.summaryRow}><View style={styles.summaryCard}><Text style={styles.summaryLabel}>IN</Text><Text style={styles.summaryValue}>{formatMoney(viewModel.transactions.reduce((sum, item) => sum + (item.moneyIn ?? 0), 0))}</Text></View><View style={styles.summaryCard}><Text style={styles.summaryLabel}>OUT</Text><Text style={styles.summaryValue}>{formatMoney(viewModel.transactions.reduce((sum, item) => sum + (item.moneyOut ?? 0), 0))}</Text></View><View style={styles.summaryCard}><Text style={styles.summaryLabel}>FEES</Text><Text style={styles.summaryValue}>{formatMoney(viewModel.transactions.reduce((sum, item) => sum + (item.fee ?? 0), 0))}</Text></View></View>
    <View style={styles.section}><View style={styles.tabRow}><Pressable onPress={() => viewModel.setMode('breakdown')} style={[styles.tab, viewModel.mode === 'breakdown' && styles.tabActive]}><Text style={[styles.tabText, viewModel.mode === 'breakdown' && styles.tabTextActive]}>Breakdown</Text></Pressable><Pressable onPress={() => viewModel.setMode('transactions')} style={[styles.tab, viewModel.mode === 'transactions' && styles.tabActive]}><Text style={[styles.tabText, viewModel.mode === 'transactions' && styles.tabTextActive]}>Transactions</Text></Pressable></View></View>
    {viewModel.refreshFailure ? <FeedbackNotice title="Couldn’t refresh" message={loadFailureCopy(viewModel.refreshFailure, true)} tone="warning" actionLabel="Try again" onAction={viewModel.reload} /> : null}
    <Text style={[styles.sectionTitle, { marginTop: 22 }]}>Total {formatMoney(viewModel.total)}</Text>
    {viewModel.isLoading || viewModel.error ? <TransactionState emptyTitle="No category data" emptyCopy="Transactions assigned to this category will appear here." error={viewModel.error ? loadFailureCopy(viewModel.error, false) : null} isLoading={viewModel.isLoading} onRetry={viewModel.reload} styles={styles} /> : viewModel.mode === 'breakdown' ? <View>{viewModel.breakdown.map((item) => <View key={item.name} style={styles.breakdownRow}><View style={styles.breakdownTop}><Text style={styles.breakdownName}>{item.name}</Text><Text style={styles.breakdownValue}>{formatMoney(item.amount)}</Text></View><View style={styles.breakdownBarTrack}><View style={[styles.breakdownBar, { width: `${Math.max(item.percentage * 100, item.amount > 0 ? 2 : 0)}%` }]} /></View></View>)}</View> : <View style={styles.section}>{viewModel.transactions.map((transaction) => <TransactionRow key={`${transaction.provider}-${transaction.id}`} rowRef={(row) => { sheet.registerRow(ledgerRowKey(transaction), row); }} onPress={() => sheet.open(transaction)} styles={styles} transaction={transaction} />)}</View>}
    {sheet.transaction ? <TransactionActionSheet key={ledgerRowKey(sheet.transaction)} client={client} transaction={sheet.transaction}
      onClose={() => sheet.close()} onNavigate={(route, transaction) => {
        sheet.close(false);
        if (route === 'EditDescription' || route === 'ChangeCategory' || route === 'Split') {
          navigation.navigate(route, { transaction, originRouteKey: routeKey });
        } else {
          navigation.navigate(route, { transaction });
        }
      }}
      onUpdated={(updated, kind) => {
        if (kind !== 'category') {
          viewModel.updateTransaction(updated);
        }
        viewModel.reload();
      }} /> : null}
  </TransactionScreenLayout>;
}
