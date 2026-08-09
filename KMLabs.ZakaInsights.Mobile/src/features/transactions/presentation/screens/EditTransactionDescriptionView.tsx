import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useEditTransactionDescriptionViewModel } from '../../viewmodels/useEditTransactionDescriptionViewModel';
import { formatDate } from '../../viewmodels/transactionFormatting';
import { TransactionCheckBox } from '../components/TransactionCheckBox';
import { TransactionField } from '../components/TransactionField';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { createTransactionStyles } from '../transactionStyles';

interface EditTransactionDescriptionViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'EditDescription'>;
  transaction: TransactionRecord;
}

export function EditTransactionDescriptionView({ client, navigation, transaction }: EditTransactionDescriptionViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useEditTransactionDescriptionViewModel(client, transaction);
  return <TransactionScreenLayout title="Change description" subtitle={`${transaction.provider} · ${formatDate(transaction.date)}`} onBack={() => navigation.goBack()}>
    <TransactionField label="Current description" styles={styles} value={transaction.description} />
    <TransactionField label="Category" styles={styles} value={transaction.categoryOverride || transaction.category} />
    <TransactionField label="Original description" styles={styles} value={transaction.originalDescription} />
    <TransactionField label="New description" placeholder="Enter a description" multiline styles={styles} value={viewModel.description} onChangeText={viewModel.setDescription} />
    <TransactionCheckBox label="Apply to all matching transactions" styles={styles} value={viewModel.applyToMatching} onChange={viewModel.setApplyToMatching} />
    {viewModel.error ? <Text style={[styles.helper, styles.errorCopy]}>{viewModel.error}</Text> : null}
    <View style={styles.footerActions}><ActionButton label="Cancel" onPress={() => navigation.goBack()} primary={false} styles={styles} /><ActionButton disabled={viewModel.isLoading} label="Save description" onPress={async () => { if (await viewModel.save()) navigation.goBack(); }} primary styles={styles} /></View>
  </TransactionScreenLayout>;
}

function ActionButton({ label, onPress, primary, disabled = false, styles }: { label: string; onPress: () => void; primary: boolean; disabled?: boolean; styles: ReturnType<typeof createTransactionStyles> }) {
  return <Pressable disabled={disabled} onPress={onPress} style={[styles.button, primary ? styles.primaryButton : styles.secondaryButton, disabled && styles.disabledButton]}><Text style={primary ? styles.primaryButtonText : styles.secondaryButtonText}>{label}</Text></Pressable>;
}
