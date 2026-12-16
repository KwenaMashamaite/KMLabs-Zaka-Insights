import { TransactionMatchPanel } from '../components/TransactionMatchPanel';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useRef } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { formatDate, formatMoney } from '../../viewmodels/transactionFormatting';
import { ledgerAccountSuffix, ledgerAmount, transactionAmountColor } from '../../viewmodels/transactionLedgerPresentation';
import { useChangeTransactionCategoryViewModel } from '../../viewmodels/useChangeTransactionCategoryViewModel';
import { ProviderCategorySelector } from '../components/ProviderCategorySelector';
import { useTransactionChanges } from '../TransactionChanges';

interface ChangeTransactionCategoryViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'ChangeCategory'>;
  transaction: TransactionRecord;
  originRouteKey: string;
}

export function ChangeTransactionCategoryView({ client, navigation, transaction, originRouteKey }: ChangeTransactionCategoryViewProps) {
  const { colors } = useAppTheme();
  const viewModel = useChangeTransactionCategoryViewModel(client, transaction);
  const { publish } = useTransactionChanges();
  const saving = useRef(false);
  const name = transaction.nameOverride || transaction.descriptionOverride || transaction.description;
  const amount = ledgerAmount(transaction);
  const signedAmount = amount.amount == null ? '—'
    : (amount.direction === 'in' ? '+' : amount.direction === 'out' ? '−' : '') + formatMoney(amount.amount);

  useEffect(() => navigation.addListener('beforeRemove', (event) => {
    if (saving.current) {
      event.preventDefault();
    }
  }), [navigation]);

  const goBack = () => {
    if (!saving.current) {
      navigation.goBack();
    }
  };

  const save = async () => {
    if (saving.current) {
      return;
    }
    saving.current = true;
    try {
      const updated = await viewModel.save();
      if (updated) {
        publish(originRouteKey, updated, 'category');
        saving.current = false;
        navigation.goBack();
      }
    } finally {
      saving.current = false;
    }
  };

  return (
    <Screen
      header={<ScreenHeader eyebrow="Transactions" title="Change category" description="Choose where this transaction should be grouped." subtitle={name + ' · ' + transaction.provider} onBack={goBack} />}
      footer={<ConfirmationActions
        confirmLabel="Save category" busy={viewModel.isSaving}
        confirmDisabled={!viewModel.categoriesLoaded || viewModel.isLoadingCategories || Boolean(viewModel.loadFailure) || viewModel.categoryOptions.length === 0}
        onCancel={goBack} onConfirm={() => void save()}
      />}
    >
      <TransactionMatchPanel transaction={transaction} style={styles.summary}>
        <View style={styles.summaryRow}>
          <Text style={[styles.name, { color: colors.text }]}>{name}</Text>
          <Text style={[styles.amount, { color: transactionAmountColor(amount.direction, colors) }]}>{signedAmount}</Text>
        </View>
        <Text style={[typography.caption, { color: colors.muted }]}>
          {[formatDate(transaction.date), transaction.provider, ledgerAccountSuffix(transaction.accountNumber)].filter(Boolean).join(' · ')}
        </Text>
      </TransactionMatchPanel>
      <View style={styles.group}>
        {[
          ['Original description', transaction.originalDescription || transaction.description],
          ['Current category', transaction.categoryOverride || transaction.category || 'Uncategorised'],
        ].map(([label, value]) => (
          <View key={label} style={styles.detailRow}>
            <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
            <Text style={[styles.detailValue, { color: colors.text }]}>{value}</Text>
          </View>
        ))}
      </View>
      <View style={styles.group}>
        <ProviderCategorySelector
          category={viewModel.category}
          provider={transaction.provider}
          options={viewModel.categoryOptions}
          disabled={!viewModel.categoriesLoaded || viewModel.isLoadingCategories || Boolean(viewModel.loadFailure) || viewModel.isSaving}
          valueWhenEmpty={viewModel.loadFailure ? 'Categories unavailable'
            : !viewModel.categoriesLoaded ? 'Loading categories…' : 'Choose a category'}
          error={viewModel.validationError ?? undefined}
          onChange={viewModel.setCategory}
        />
        {viewModel.loadFailure ? (
          <FeedbackNotice title="Couldn’t load provider categories" message={loadFailureCopy(viewModel.loadFailure, false)}
            actionLabel="Try again" onAction={() => void viewModel.loadCategories()} />
        ) : null}
        {viewModel.categoriesLoaded && !viewModel.isLoadingCategories && !viewModel.loadFailure && viewModel.categoryOptions.length === 0 ? (
          <Text accessibilityLiveRegion="polite" style={[typography.caption, { color: colors.muted }]}>
            No categories are available for this provider.
          </Text>
        ) : null}
        <SelectablePanel multiple label="Matching existing transactions"
          description="Apply this category to matching transactions already imported."
          selected={viewModel.applyToMatching} onPress={() => { if (!saving.current) viewModel.setApplyToMatching(!viewModel.applyToMatching); }} />
        <SelectablePanel multiple label="Matching future transactions"
          description="Use this category for matching future imports."
          selected={viewModel.applyToFuture} onPress={() => { if (!saving.current) viewModel.setApplyToFuture(!viewModel.applyToFuture); }} />
        {viewModel.saveFailure ? <FeedbackNotice title="Couldn’t save the category" message={loadFailureCopy(viewModel.saveFailure, false)} /> : null}
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  summary: { gap: spacing.xs },
  summaryRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', gap: spacing.sm },
  name: { ...typography.contentHeading, flexGrow: 1, flexShrink: 1 },
  amount: { ...typography.contentHeading },
  group: { gap: spacing.sm, marginTop: spacing.md },
  detailRow: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm },
  detailValue: { ...typography.body, flexShrink: 1, fontWeight: '700' },
});
