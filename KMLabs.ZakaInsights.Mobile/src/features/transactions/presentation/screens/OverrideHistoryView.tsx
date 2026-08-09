import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useOverrideHistoryViewModel } from '../../viewmodels/useOverrideHistoryViewModel';
import { formatDate } from '../../viewmodels/transactionFormatting';
import { TransactionEditSummaryCard } from '../components/TransactionEditSummaryCard';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { TransactionState } from '../components/TransactionState';
import { createTransactionStyles } from '../transactionStyles';

interface OverrideHistoryViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'OverrideHistory'>;
  transaction: TransactionRecord;
}

function formatHistoryDate(value: string): string {
  return new Intl.DateTimeFormat('en-ZA', { day: '2-digit', month: 'short', hour: '2-digit', minute: '2-digit' }).format(new Date(value));
}

export function OverrideHistoryView({ client, navigation, transaction }: OverrideHistoryViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useOverrideHistoryViewModel(client, transaction);
  const description = transaction.descriptionOverride || transaction.nameOverride || transaction.description;
  const category = transaction.categoryOverride || transaction.category;

  return <TransactionScreenLayout eyebrow={`${transaction.provider} · ${formatDate(transaction.date)}`} title="Override history" onBack={() => navigation.goBack()} footer={<Pressable onPress={() => navigation.goBack()} style={[styles.button, styles.secondaryButton]}><Text style={styles.secondaryButtonText}>Close</Text></Pressable>}>
    <TransactionEditSummaryCard styles={styles} fields={[{ label: 'Transaction', value: `${description} · ${category}` }]} />
    {viewModel.isLoading || viewModel.error || viewModel.entries.length === 0 ? <TransactionState emptyTitle="No override history" emptyCopy="Changes to this transaction will appear here." error={viewModel.error} isLoading={viewModel.isLoading} styles={styles} /> : <View style={styles.historyTimeline}>{viewModel.entries.map((entry) => <View key={entry.id} style={styles.historyEntry}><View style={styles.historyDot} /><View style={styles.historyTop}><Text style={styles.historyField}>{entry.field}</Text><Text style={styles.historyDate}>{formatHistoryDate(entry.changedAtUtc)}</Text></View><View style={styles.historyValueRow}><Text style={styles.historyValues}>{entry.previousValue || 'Original'}</Text><Text style={styles.historyArrow}>→</Text><Text style={[styles.historyValues, { flex: 1, marginTop: 0 }]}>{entry.newValue || 'Reverted'}</Text></View></View>)}</View>}
  </TransactionScreenLayout>;
}
