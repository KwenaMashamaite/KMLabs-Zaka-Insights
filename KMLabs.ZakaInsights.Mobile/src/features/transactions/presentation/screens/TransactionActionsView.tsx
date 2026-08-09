import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionActionsViewModel } from '../../viewmodels/useTransactionActionsViewModel';
import { formatDate, formatMoney } from '../../viewmodels/transactionFormatting';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { TransactionStyles, createTransactionStyles } from '../transactionStyles';

interface TransactionActionsViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Actions'>;
  transaction: TransactionRecord;
}

function ActionItem({ label, hint, onPress, styles }: { label: string; hint: string; onPress: () => void; styles: TransactionStyles }) {
  return <Pressable onPress={onPress} style={styles.actionRow}><View style={{ flex: 1 }}><Text style={styles.actionLabel}>{label}</Text><Text style={styles.actionHint}>{hint}</Text></View><Text style={styles.actionChevron}>›</Text></Pressable>;
}

export function TransactionActionsView({ client, navigation, transaction }: TransactionActionsViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useTransactionActionsViewModel(client, transaction);
  return <TransactionScreenLayout title={viewModel.title} subtitle={`${transaction.provider} · ${formatDate(transaction.date)}`} onBack={() => navigation.goBack()}>
    <View style={styles.actionCard}><Text style={styles.actionCardTitle}>{formatMoney(viewModel.amount)}</Text><Text style={styles.actionCardMeta}>{viewModel.effectiveCategory} · {transaction.accountNumber}</Text></View>
    <View style={styles.section}><ActionItem hint="Create child transactions and reconcile the total" label="Split transaction" onPress={() => navigation.navigate('Split', { transaction })} styles={styles} /><ActionItem hint="See every description and category change" label="Override history" onPress={() => navigation.navigate('OverrideHistory', { transaction })} styles={styles} /><ActionItem hint="Change this transaction’s displayed description" label="Edit description" onPress={() => navigation.navigate('EditDescription', { transaction })} styles={styles} /><ActionItem hint="Remove the current description override" label="Revert description" onPress={() => void viewModel.revertDescription()} styles={styles} /><ActionItem hint="Choose a different category" label="Edit category" onPress={() => navigation.navigate('ChangeCategory', { transaction })} styles={styles} /><ActionItem hint="Remove the current category override" label="Revert category" onPress={() => void viewModel.revertCategory()} styles={styles} />{viewModel.error ? <Text style={[styles.helper, styles.errorCopy]}>{viewModel.error}</Text> : null}</View>
  </TransactionScreenLayout>;
}
