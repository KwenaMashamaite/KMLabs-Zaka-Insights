import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useChangeTransactionCategoryViewModel } from '../../viewmodels/useChangeTransactionCategoryViewModel';
import { TransactionDropdownField } from '../components/TransactionDropdownField';
import { TransactionEditSummaryCard } from '../components/TransactionEditSummaryCard';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { TransactionScopeOption } from '../components/TransactionScopeOption';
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
  const options = viewModel.categoryOptions.map((option) => ({ label: option, value: option }));
  const currentDescription = transaction.descriptionOverride || transaction.nameOverride || transaction.description;
  const currentCategory = transaction.categoryOverride || transaction.category;

  return <TransactionScreenLayout eyebrow={transaction.provider} title="Change category" onBack={() => navigation.goBack()} footer={<View style={styles.footerActions}><Pressable onPress={() => navigation.goBack()} style={[styles.button, styles.secondaryButton]}><Text style={styles.secondaryButtonText}>Cancel</Text></Pressable><Pressable disabled={viewModel.isLoading} onPress={async () => { if (await viewModel.save()) navigation.popToTop(); }} style={[styles.button, styles.primaryButton, viewModel.isLoading && styles.disabledButton]}><Text style={styles.primaryButtonText}>Save category</Text></Pressable></View>}>
    <TransactionEditSummaryCard styles={styles} fields={[{ label: 'Description', value: currentDescription }, { label: 'Current category', value: currentCategory }]} />
    <View style={styles.section}><TransactionDropdownField label="New category" styles={styles} value={viewModel.category || 'Choose a category'} selectedValues={viewModel.category ? [viewModel.category] : []} options={options} onChange={(values) => viewModel.setCategory(values[0] ?? '')} emptyLabel={viewModel.isLoading ? 'Loading provider categories…' : 'No provider categories available'} /></View>
    <TransactionScopeOption styles={styles} title="Apply to all transactions" helper="Update matching existing transactions." value={viewModel.applyToMatching} onChange={viewModel.setApplyToMatching} />
    <TransactionScopeOption styles={styles} title="Apply to future transactions" helper="Automatically update matching transactions after future imports." value={viewModel.applyToFuture} onChange={viewModel.setApplyToFuture} />
    <View style={styles.infoCard}><Text style={styles.infoCardTitle}>SCOPE</Text><Text style={styles.infoCardText}>The selected transaction is always updated. Matching and future updates remain explicit choices.</Text></View>
    {viewModel.error ? <Text style={[styles.helper, styles.errorCopy]}>{viewModel.error}</Text> : null}
  </TransactionScreenLayout>;
}
