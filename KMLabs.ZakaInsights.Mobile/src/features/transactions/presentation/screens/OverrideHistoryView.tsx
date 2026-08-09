import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useOverrideHistoryViewModel } from '../../viewmodels/useOverrideHistoryViewModel';
import { formatDate } from '../../viewmodels/transactionFormatting';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { TransactionState } from '../components/TransactionState';
import { createTransactionStyles } from '../transactionStyles';

interface OverrideHistoryViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'OverrideHistory'>;
  transaction: TransactionRecord;
}

export function OverrideHistoryView({ client, navigation, transaction }: OverrideHistoryViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useOverrideHistoryViewModel(client, transaction);
  return <TransactionScreenLayout title="Override history" subtitle={`${transaction.provider} · ${formatDate(transaction.date)}`} onBack={() => navigation.goBack()}>
    <View style={styles.actionCard}><Text style={styles.actionCardTitle}>{transaction.nameOverride || transaction.description}</Text><Text style={styles.actionCardMeta}>{transaction.categoryOverride || transaction.category}</Text></View>
    {viewModel.isLoading || viewModel.error || viewModel.entries.length === 0 ? <TransactionState emptyTitle="No override history" emptyCopy="Changes to this transaction will appear here." error={viewModel.error} isLoading={viewModel.isLoading} styles={styles} /> : viewModel.entries.map((entry) => <View key={entry.id} style={styles.historyEntry}><View style={styles.historyTop}><Text style={styles.historyField}>{entry.field}</Text><Text style={styles.historyDate}>{formatDate(entry.changedAtUtc)}</Text></View><Text style={styles.historyValues}>{entry.previousValue || 'Original'} → {entry.newValue || 'Reverted'}</Text></View>)}
    <Pressable onPress={() => navigation.goBack()} style={[styles.button, styles.secondaryButton, { marginTop: 22 }]}><Text style={styles.secondaryButtonText}>Close</Text></Pressable>
  </TransactionScreenLayout>;
}
