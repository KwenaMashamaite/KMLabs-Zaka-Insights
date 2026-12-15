import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useEditTransactionDescriptionViewModel } from '../../viewmodels/useEditTransactionDescriptionViewModel';
import { TransactionEditSummaryCard } from '../components/TransactionEditSummaryCard';
import { TransactionField } from '../components/TransactionField';
import { TransactionScopeOption } from '../components/TransactionScopeOption';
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
  const currentDescription = transaction.descriptionOverride || transaction.nameOverride || transaction.description;
  const currentCategory = transaction.categoryOverride || transaction.category;

  const footer = (
    <View style={styles.footerActions}>
      <Pressable onPress={() => navigation.goBack()} style={[styles.button, styles.secondaryButton]}>
        <Text style={styles.secondaryButtonText}>Cancel</Text>
      </Pressable>
      <Pressable
        disabled={viewModel.isLoading}
        onPress={async () => {
          if (await viewModel.save()) {
            navigation.popToTop();
          }
        }}
        style={[styles.button, styles.primaryButton, viewModel.isLoading && styles.disabledButton]}
      >
        <Text style={styles.primaryButtonText}>{viewModel.isLoading ? 'Saving…' : 'Save description'}</Text>
      </Pressable>
    </View>
  );

  return (
    <Screen
      footer={footer}
      header={<ScreenHeader eyebrow={transaction.provider} onBack={() => navigation.goBack()} title="Change description" />}
    >
      <TransactionEditSummaryCard styles={styles} fields={[
        { label: 'Current description', value: currentDescription },
        { label: 'Category', value: currentCategory },
        { label: 'Original description', value: transaction.originalDescription },
      ]} />
      <View style={styles.section}>
        <TransactionField
          label="New description"
          placeholder="Enter a description"
          multiline
          styles={styles}
          value={viewModel.description}
          onChangeText={viewModel.setDescription}
        />
      </View>
      <TransactionScopeOption
        styles={styles}
        title="Apply to all transactions"
        helper="Update existing transactions with the same description and category."
        value={viewModel.applyToMatching}
        onChange={viewModel.setApplyToMatching}
      />
      {viewModel.validationError ? <FeedbackNotice title={viewModel.validationError} /> : null}
      {viewModel.failure ? (
        <View style={styles.section}>
          <FeedbackNotice title="Couldn’t save this change" message={loadFailureCopy(viewModel.failure, false)} />
        </View>
      ) : null}
    </Screen>
  );
}
