import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useSplitTransactionViewModel } from '../../viewmodels/useSplitTransactionViewModel';
import { formatDate, formatMoney } from '../../viewmodels/transactionFormatting';
import { TransactionField } from '../components/TransactionField';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { createTransactionStyles } from '../transactionStyles';

interface SplitTransactionViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Split'>;
  transaction: TransactionRecord;
}

export function SplitTransactionView({ client, navigation, transaction }: SplitTransactionViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useSplitTransactionViewModel(client, transaction);
  return <TransactionScreenLayout title="Manage split" subtitle={`${transaction.provider} · ${formatDate(transaction.date)}`} onBack={() => navigation.goBack()} headerAction={{ label: 'Revert', onPress: async () => { if (await viewModel.revert()) navigation.goBack(); } }}>
    <View style={styles.splitParent}><Text style={styles.transactionDescription}>{transaction.nameOverride || transaction.description}</Text><Text style={styles.transactionMeta}>{transaction.categoryOverride || transaction.category}</Text><Text style={[styles.summaryValue, { marginTop: 12 }]}>{formatMoney(viewModel.parentAmount)}</Text></View>
    <Text style={styles.helper}>Split children must add up exactly to the parent transaction amount.</Text>
    {viewModel.children.map((child, index) => <View key={`${index}-${child.description}`} style={styles.splitChild}><View style={styles.splitChildHeader}><Text style={styles.splitChildTitle}>Child {index + 1}</Text><Pressable onPress={() => viewModel.removeChild(index)}><Text style={styles.removeText}>Remove</Text></Pressable></View><TransactionField label="Description" placeholder="Child description" styles={styles} value={child.description} onChangeText={(value) => viewModel.setChild(index, { ...child, description: value })} /><TransactionField label="Amount" placeholder="0.00" styles={styles} value={child.amount} onChangeText={(value) => viewModel.setChild(index, { ...child, amount: value })} /><TransactionField label="Category" placeholder="Child category" styles={styles} value={child.category} onChangeText={(value) => viewModel.setChild(index, { ...child, category: value })} /></View>)}
    <Pressable onPress={viewModel.addChild} style={styles.addButton}><Text style={styles.addButtonText}>＋ Add child</Text></Pressable>
    <View style={styles.splitTotalRow}><Text style={styles.splitTotalLabel}>Children total</Text><Text style={styles.splitTotalValue}>{formatMoney(viewModel.childrenTotal)}</Text></View>
    <Text style={viewModel.isBalanced ? styles.balanced : styles.unbalanced}>{viewModel.isBalanced ? 'Balanced' : 'Not balanced'}</Text>
    {viewModel.error ? <Text style={[styles.helper, styles.errorCopy]}>{viewModel.error}</Text> : null}
    <Pressable disabled={!viewModel.isBalanced || viewModel.isLoading} onPress={async () => { if (await viewModel.save()) navigation.goBack(); }} style={[styles.button, styles.primaryButton, { marginTop: 22 }, (!viewModel.isBalanced || viewModel.isLoading) && styles.disabledButton]}><Text style={styles.primaryButtonText}>Save split</Text></Pressable>
  </TransactionScreenLayout>;
}
