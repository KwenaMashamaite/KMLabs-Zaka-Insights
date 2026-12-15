import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing } from '../../../../theme/layoutTokens';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useChangeTransactionCategoryViewModel } from '../../viewmodels/useChangeTransactionCategoryViewModel';
import { TransactionDropdownField } from '../components/TransactionDropdownField';
import { TransactionEditSummaryCard } from '../components/TransactionEditSummaryCard';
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

  return (
    <Screen
      header={<ScreenHeader eyebrow={transaction.provider} onBack={() => navigation.goBack()} title="Change category" />}
      footer={
        <View style={layout.actions}>
          <ActionButton label="Cancel" variant="secondary" onPress={() => navigation.goBack()} style={layout.action} />
          <ActionButton
            label="Save category"
            disabled={viewModel.isLoading}
            onPress={async () => {
              if (await viewModel.save()) {
                navigation.popToTop();
              }
            }}
            style={layout.action}
          />
        </View>
      }
    >
      <TransactionEditSummaryCard
        sharedPanel
        styles={styles}
        fields={[
          { label: 'Description', value: currentDescription },
          { label: 'Current category', value: currentCategory },
        ]}
      />
      <View style={styles.section}>
        <TransactionDropdownField
          sharedControls
          searchable
          searchPlaceholder="Search categories"
          label="New category"
          styles={styles}
          value={viewModel.category || 'Choose a category'}
          selectedValues={viewModel.category ? [viewModel.category] : []}
          options={options}
          onChange={(values) => viewModel.setCategory(values[0] ?? '')}
          emptyLabel={viewModel.isLoading ? 'Loading provider categories…' : 'No provider categories available'}
        />
      </View>
      <TransactionScopeOption
        styles={styles}
        title="Apply to all transactions"
        helper="Update matching existing transactions."
        value={viewModel.applyToMatching}
        onChange={viewModel.setApplyToMatching}
      />
      <TransactionScopeOption
        styles={styles}
        title="Apply to future transactions"
        helper="Automatically update matching transactions after future imports."
        value={viewModel.applyToFuture}
        onChange={viewModel.setApplyToFuture}
      />
      <View style={styles.infoCard}>
        <Text style={styles.infoCardTitle}>SCOPE</Text>
        <Text style={styles.infoCardText}>The selected transaction is always updated. Matching and future updates remain explicit choices.</Text>
      </View>
      {viewModel.error ? <Text style={[styles.helper, styles.errorCopy]}>{viewModel.error}</Text> : null}
    </Screen>
  );
}

const layout = StyleSheet.create({
  actions: { flexDirection: 'row', gap: spacing.sm },
  action: { flex: 1 },
});
