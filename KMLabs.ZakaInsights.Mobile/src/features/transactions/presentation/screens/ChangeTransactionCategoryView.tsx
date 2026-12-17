import { TransactionMatchPanel } from '../components/TransactionMatchPanel';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useRef } from 'react';
import { SettingRow } from 'kmlabs.components.reactnative';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { Panel } from '../../../../shared/components/Panel';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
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
import { toggleHelp } from '../../../settings/presentation/SettingsHelpFormats';
import { useTransactionChanges } from '../TransactionChanges';

interface ChangeTransactionCategoryViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'ChangeCategory'>;
  transaction: TransactionRecord;
  originRouteKey: string;
}

const categoryScopeChoices = {
  existing: {
    label: 'Matching existing transactions',
    hint: 'Also change the category on matching transactions already imported.',
    information: toggleHelp('matching existing transactions',
      'Choose whether this change applies to matching transactions you’ve already imported.',
      'Saving updates this transaction and any existing transactions that match it.',
      'Other transactions already imported keep their current category.'),
  },
  future: {
    label: 'Matching future transactions',
    hint: 'Use this category for matching transactions in future imports.',
    information: toggleHelp('matching future transactions',
      'Choose whether to reuse this category when you import more transactions.',
      'New matching transactions use this category when you import them.',
      'New imports are categorised as usual. This change does not set a rule for future imports.'),
  },
};

export function ChangeTransactionCategoryView({ client, navigation, transaction, originRouteKey }: ChangeTransactionCategoryViewProps) {
  const { colors } = useAppTheme();
  const viewModel = useChangeTransactionCategoryViewModel(client, transaction);
  const { publish } = useTransactionChanges();
  const saving = useRef(false);
  const name = transaction.nameOverride || transaction.descriptionOverride || transaction.description;
  const originalDescription = transaction.originalDescription || transaction.description;
  const normalizeDescription = (value: string) => value.trim().replace(/\s+/g, ' ').toLowerCase();
  const showOriginal = normalizeDescription(originalDescription) !== normalizeDescription(name);
  const currentCategory = transaction.categoryOverride || transaction.category || 'Uncategorised';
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
      header={<ScreenHeader eyebrow="Transactions" title="Change category" description="Choose where this transaction should be grouped." onBack={goBack} />}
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
        {showOriginal ? (
          <View style={[styles.descriptionRow, { borderColor: colors.softBorder }]}>
            <Text style={[typography.caption, { color: colors.muted }]}>Original description</Text>
            <Text style={[styles.detailValue, { color: colors.text }]}>{originalDescription}</Text>
          </View>
        ) : null}
        <View style={[styles.categoryRow, { borderColor: colors.softBorder }]}>
          <Text style={[typography.caption, { color: colors.muted }]}>Current category</Text>
          <Text style={[styles.detailValue, styles.categoryValue, { color: colors.text }]}>{currentCategory}</Text>
        </View>
      </TransactionMatchPanel>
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
        <Panel style={styles.scopeOptions}>
          <CategoryScopeChoice {...categoryScopeChoices.existing} selected={viewModel.applyToMatching} disabled={viewModel.isSaving}
            onPress={() => { if (!saving.current) viewModel.setApplyToMatching(!viewModel.applyToMatching); }} />
          <CategoryScopeChoice {...categoryScopeChoices.future} selected={viewModel.applyToFuture} disabled={viewModel.isSaving}
            onPress={() => { if (!saving.current) viewModel.setApplyToFuture(!viewModel.applyToFuture); }} />
        </Panel>
        {viewModel.saveFailure ? <FeedbackNotice title="Couldn’t save the category" message={loadFailureCopy(viewModel.saveFailure, false)} /> : null}
      </View>
    </Screen>
  );
}

function CategoryScopeChoice({ label, hint, information, selected, disabled, onPress }: {
  label: string; hint: string; information: ReturnType<typeof toggleHelp>; selected: boolean; disabled: boolean; onPress: () => void;
}) {
  return <SettingRow label={label} hint={hint} information={information}>
    <Pressable accessibilityLabel={label} accessibilityRole="checkbox" accessibilityState={{ checked: selected, disabled }}
      disabled={disabled} onPress={onPress} style={styles.checkbox}>
      <SelectionMark multiple selected={selected} />
    </Pressable>
  </SettingRow>;
}

const styles = StyleSheet.create({
  summary: { gap: spacing.xs },
  summaryRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', gap: spacing.sm },
  name: { ...typography.contentHeading, flexGrow: 1, flexShrink: 1 },
  amount: { ...typography.contentHeading },
  group: { gap: spacing.sm, marginTop: spacing.md },
  descriptionRow: { borderTopWidth: StyleSheet.hairlineWidth, marginTop: spacing.xs, paddingTop: spacing.sm, gap: spacing.xs },
  categoryRow: { alignItems: 'baseline', borderTopWidth: StyleSheet.hairlineWidth, flexDirection: 'row', flexWrap: 'wrap',
    gap: spacing.sm, justifyContent: 'space-between', marginTop: spacing.xs, paddingTop: spacing.sm },
  categoryValue: { textAlign: 'right' },
  scopeOptions: { gap: spacing.sm },
  checkbox: { alignItems: 'center', justifyContent: 'center', minHeight: 44, minWidth: 44 },
  detailValue: { ...typography.body, flexShrink: 1, fontWeight: '700' },
});
