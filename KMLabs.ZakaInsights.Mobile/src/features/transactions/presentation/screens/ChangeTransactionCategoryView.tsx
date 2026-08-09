import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useChangeTransactionCategoryViewModel } from '../../viewmodels/useChangeTransactionCategoryViewModel';
import { formatDate } from '../../viewmodels/transactionFormatting';
import { TransactionCheckBox } from '../components/TransactionCheckBox';
import { TransactionField } from '../components/TransactionField';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { TransactionState } from '../components/TransactionState';
import { createTransactionStyles } from '../transactionStyles';

interface ChangeTransactionCategoryViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'ChangeCategory'>;
  transaction: TransactionRecord;
}

export function ChangeTransactionCategoryView({ client, navigation, transaction }: ChangeTransactionCategoryViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useChangeTransactionCategoryViewModel(client, transaction);
  return <TransactionScreenLayout title="Change category" subtitle={`${transaction.provider} · ${formatDate(transaction.date)}`} onBack={() => navigation.goBack()}>
    <TransactionField label="Description" styles={styles} value={transaction.nameOverride || transaction.description} />
    <TransactionField label="Current category" styles={styles} value={transaction.categoryOverride || transaction.category} />
    <TransactionField label="New category" placeholder="Choose a category" styles={styles} value={viewModel.category} onChangeText={viewModel.setCategory}><Text style={styles.fieldIcon}>⌄</Text></TransactionField>
    {viewModel.categories.slice(0, 8).map((category) => <Pressable key={category.id} onPress={() => viewModel.setCategory(category.name)} style={styles.categoryRow}><Text style={styles.categoryName}>{category.name}</Text><Text style={styles.actionChevron}>›</Text></Pressable>)}
    <Text style={[styles.eyebrow, { marginTop: 25 }]}>Scope</Text>
    <TransactionCheckBox label="Apply to all matching transactions" styles={styles} value={viewModel.applyToMatching} onChange={viewModel.setApplyToMatching} />
    <TransactionCheckBox label="Apply to future transactions" styles={styles} value={viewModel.applyToFuture} onChange={viewModel.setApplyToFuture} />
    {viewModel.error ? <Text style={[styles.helper, styles.errorCopy]}>{viewModel.error}</Text> : null}
    {viewModel.isLoading && viewModel.categories.length === 0 ? <TransactionState emptyTitle="Loading categories" emptyCopy="" error={null} isLoading styles={styles} /> : null}
    <View style={styles.footerActions}><Pressable onPress={() => navigation.goBack()} style={[styles.button, styles.secondaryButton]}><Text style={styles.secondaryButtonText}>Cancel</Text></Pressable><Pressable disabled={viewModel.isLoading} onPress={async () => { if (await viewModel.save()) navigation.goBack(); }} style={[styles.button, styles.primaryButton, viewModel.isLoading && styles.disabledButton]}><Text style={styles.primaryButtonText}>Save category</Text></Pressable></View>
  </TransactionScreenLayout>;
}
