import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useSplitTransactionViewModel } from '../../viewmodels/useSplitTransactionViewModel';
import { formatMoney, formatShortDate } from '../../viewmodels/transactionFormatting';
import { TransactionDropdownField } from '../components/TransactionDropdownField';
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
  const parent = viewModel.parentTransaction ?? transaction;
  const categoryOptions = viewModel.categoryOptions.length > 0 ? viewModel.categoryOptions : [parent.category];

  return <TransactionScreenLayout eyebrow={`${parent.provider} · ${formatShortDate(parent.date)}`} title="Manage split" onBack={() => navigation.goBack()} headerAction={parent.isSplitParent ? { label: 'Revert', onPress: async () => { if (await viewModel.revert()) navigation.popToTop(); } } : undefined} footer={<View style={styles.splitFooter}><View style={styles.balancedTotal}><Text style={styles.splitTotalLabel}>Children total</Text><Text style={styles.splitTotalValue}>{formatMoney(viewModel.childrenTotal)} / {formatMoney(viewModel.parentAmount)}</Text><Text style={viewModel.isBalanced ? styles.balanced : styles.unbalanced}>{viewModel.isBalanced ? 'Balanced' : 'Not balanced'}</Text></View><Pressable disabled={viewModel.isLoading} onPress={async () => { if (await viewModel.save()) navigation.popToTop(); }} style={[styles.button, styles.primaryButton, viewModel.isLoading && styles.disabledButton]}><Text style={styles.primaryButtonText}>Save split</Text></Pressable></View>}>
    <View style={styles.splitParent}><Text style={styles.splitParentLabel}>Parent description</Text><Text style={styles.transactionDescription}>{parent.nameOverride || parent.description}</Text><View style={styles.splitParentMeta}><Text style={styles.transactionMeta}>{parent.categoryOverride || parent.category}</Text><Text style={styles.summaryValue}>{formatMoney(viewModel.parentAmount)}</Text></View></View>
    <Text style={styles.splitInfo}>The original bank record stays visible. Budgets, reports and insights use the children while this split is active.</Text>
    {viewModel.children.map((child, index) => <View key={`child-${index}`} style={styles.splitChild}><View style={styles.splitChildHeader}><Text style={styles.splitChildTitle}>Child {index + 1}</Text>{viewModel.children.length > 2 ? <Pressable accessibilityRole="button" onPress={() => viewModel.removeChild(index)}><Text style={styles.removeText}>Remove</Text></Pressable> : null}</View><TransactionField label="Description" placeholder="Enter a description" styles={styles} value={child.description} onChangeText={(value) => viewModel.setChild(index, { ...child, description: value })} /><View style={styles.splitChildFields}><View style={styles.splitChildField}><TransactionField label="Amount" placeholder="0.00" styles={styles} value={child.amount} onChangeText={(value) => viewModel.setChildAmount(index, value)} /></View><View style={styles.splitChildField}><TransactionDropdownField label="Category" styles={styles} value={child.category || 'Choose a category'} selectedValues={child.category ? [child.category] : []} options={categoryOptions.map((option) => ({ label: option, value: option }))} onChange={(values) => viewModel.setChild(index, { ...child, category: values[0] ?? '' })} emptyLabel="No provider categories available" /></View></View></View>)}
    <Pressable onPress={viewModel.addChild} style={styles.addButton}><Text style={styles.addButtonText}>+ Add child</Text></Pressable>
    {viewModel.error ? <Text style={[styles.helper, styles.errorCopy]}>{viewModel.error}</Text> : null}
  </TransactionScreenLayout>;
}
