import { ErrorNotice } from '../../../../shared/feedback/ErrorNotice';
import { ErrorState } from '../../../../shared/feedback/ErrorState';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { SelectField } from '../../../../shared/components/SelectField';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../../shared/feedback/LoadingSkeleton';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionFlow, TransactionFilterState } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionFiltersViewModel } from '../../viewmodels/useTransactionFiltersViewModel';
import {
  accountKey, availableAccounts, measureBounds, MeasureField, selectedAccountKeys,
  transactionMonthOptions, withAccountKeys, withProviders,
} from '../../viewmodels/transactionFilterDraft';
import { formatTransactionPeriod } from '../../viewmodels/transactionFormatting';
import { ledgerSortLabel } from '../../viewmodels/transactionLedgerPresentation';
import { TransactionFilterCategorySheet } from '../components/TransactionFilterCategorySheet';
import { TransactionAmountBounds } from '../components/TransactionAmountBounds';
import { TransactionFilterSelectionSheet } from '../components/TransactionFilterSelectionSheet';
import { TransactionPeriodSheet } from '../components/TransactionPeriodSheet';
import { TransactionSortSheet } from '../components/TransactionSortSheet';

interface TransactionFiltersViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Filters'>;
  filter: TransactionFilterState;
}

const flowOptions: Array<{ value: 'All' | TransactionFlow; label: string }> = [
  { value: 'All', label: 'All' },
  { value: 'MoneyIn', label: 'Money in' },
  { value: 'MoneyOut', label: 'Money out' },
];

type FilterSheet = 'banks' | 'accounts' | 'period' | 'category' | 'sort';

export function TransactionFiltersView({ client, navigation, filter }: TransactionFiltersViewProps) {
  return <TransactionScopeView client={client} filter={filter} onCancel={navigation.goBack}
    onApply={(next) => navigation.popTo('Ledger', { filter: next })} />;
}

interface TransactionScopeViewProps {
  client: ITransactionsApiClient;
  filter: TransactionFilterState;
  title?: string;
  eyebrow?: string;
  onCancel: () => void;
  onApply: (filter: TransactionFilterState) => void;
}

export function TransactionScopeView({ client, filter, title = 'Filter transactions', eyebrow = 'Transactions',
  onCancel, onApply }: TransactionScopeViewProps) {
  const { colors } = useAppTheme();
  const viewModel = useTransactionFiltersViewModel(client, filter);
  const [sheet, setSheet] = useState<FilterSheet | null>(null);
  const [advanced, setAdvanced] = useState(false);
  const [scopeNotice, setScopeNotice] = useState(false);
  const draft = viewModel.filter;
  const refreshControl = useLoadRefreshControl(viewModel.state.activity, () => void viewModel.refresh());
  const ready = viewModel.state.data !== undefined;
  const accountKeys = selectedAccountKeys(viewModel.accounts, draft);
  const bankOptions = viewModel.providers.map((provider) => ({
    value: provider, label: provider,
    description: viewModel.accounts.filter((account) => account.provider === provider).length + ' imported accounts',
  }));
  const accountOptions = availableAccounts(viewModel.accounts, draft.providers).map((account) => ({
    value: accountKey(account),
    label: account.provider + ' · •••• ' + account.accountNumber.slice(-4),
    description: [account.name, account.accountType].filter(Boolean).join(' · '),
  }));
  const update = (change: Partial<TransactionFilterState>) => viewModel.setFilter({ ...draft, ...change });
  const changeMeasure = (field: MeasureField, value: string) => update({ [field]: value });
  const closeSheet = () => setSheet(null);
  const apply = () => {
    const next = viewModel.apply();
    if (next) {
      onApply(next);
    }
  };
  const clearBalance = () => update({
    minimumBalance: '', maximumBalance: '',
    sort: draft.sort.sortBy === 7 ? { sortBy: 1, direction: 2 } : draft.sort,
  });
  const advancedErrors = measureBounds.slice(1).some(([min, max]) => viewModel.errors[min] || viewModel.errors[max]);

  return (
    <Screen backdrop="home" refreshControl={refreshControl}
      header={<ScreenHeader eyebrow={eyebrow} title={title} description="Choose what to include, then tap Apply filters to see the results." onBack={onCancel} />}
      footer={
        <View style={styles.actions}>
          <ActionButton label="Cancel" variant="secondary" onPress={onCancel} style={styles.secondary} />
          <ActionButton label="Apply filters" disabled={!ready || Object.keys(viewModel.errors).length > 0} onPress={apply} style={styles.primary} />
        </View>
      }>
      <View style={styles.fields}>
        {!ready && !viewModel.state.failure ? <LoadingSkeleton label="Loading banks and accounts" rows={1} /> : null}
        {viewModel.state.failure ? ready
          ? <ErrorNotice error={viewModel.state.failure} title="Couldn’t refresh filter choices" retained
            busy={viewModel.state.activity !== 'idle'} onRetry={() => void viewModel.refresh()} />
          : <ErrorState error={viewModel.state.failure} title="Couldn’t load filter choices"
            busy={viewModel.state.activity !== 'idle'} onRetry={() => void viewModel.refresh()} />
          : null}
        <SelectField label="Banks (optional)" disabled={!ready} value={draft.providers.length ? draft.providers.join(', ') : 'All banks'} onPress={() => setSheet('banks')} />
        <SelectField label="Accounts (optional)" disabled={!ready} value={accountKeys.length ? accountKeys.length + (accountKeys.length === 1 ? ' account selected' : ' accounts selected') : 'All accounts'} onPress={() => setSheet('accounts')} />
        {scopeNotice ? <Text style={[typography.caption, { color: colors.muted }]}>Account selections were updated for the selected banks.</Text> : null}
        <SelectField label="Period" disabled={!ready} value={formatTransactionPeriod(draft, true)} error={viewModel.errors.period} onPress={() => setSheet('period')} />
        <SelectField label="Category (optional)" disabled={!viewModel.categoryScopeReady}
          expanded={sheet === 'category'} value={draft.category || 'Any category'} onPress={() => setSheet('category')} />
        {viewModel.removedCategory ? (
          <Text accessibilityLiveRegion="polite" style={[typography.caption, { color: colors.muted }]}>
            The previous category isn’t available for this selection. Showing any category.
          </Text>
        ) : null}
        <TextField label="Description (optional)" placeholder="Any description" value={draft.description} onChangeText={(description) => update({ description })} />
        <View style={styles.fieldGroup}>
          <Text style={[typography.compactLabel, { color: colors.muted }]}>Flow (optional)</Text>
          <SegmentedTabs label="Flow (optional)" options={flowOptions} value={draft.flow ?? 'All'}
            onChange={(flow) => update({ flow: flow === 'All' ? undefined : flow })} />
        </View>
        <TransactionAmountBounds label="Amount" minimum="minimumAmount" maximum="maximumAmount"
          values={draft} errors={viewModel.errors} onChange={changeMeasure} />
        <View style={styles.actions}>
          <ActionButton label={advanced || advancedErrors ? 'Hide advanced' : 'Advanced'} variant="secondary" style={styles.secondary}
            onPress={() => setAdvanced(!(advanced || advancedErrors))} disabled={advancedErrors} />
          <ActionButton label="Clear draft" variant="secondary" style={styles.secondary} onPress={() => {
            viewModel.clear();
            setScopeNotice(false);
            setAdvanced(false);
          }} />
        </View>
        {viewModel.errors.scope ? (
          <FeedbackNotice title="Check the account selection" message={viewModel.errors.scope} tone="warning"
            actionLabel={draft.minimumBalance || draft.maximumBalance || draft.sort.sortBy === 7 ? 'Clear balance filters' : undefined}
            onAction={clearBalance} />
        ) : null}
        {advanced || advancedErrors ? (
          <View style={styles.fields}>
            <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.muted }]}>Advanced filters</Text>
            <SelectField label="Sort transactions" value={ledgerSortLabel(draft.sort)} onPress={() => setSheet('sort')} />
            {measureBounds.slice(1).map(([minimum, maximum, label]) =>
              label !== 'Balance' || viewModel.singleAccount || draft.minimumBalance || draft.maximumBalance ? (
                <TransactionAmountBounds key={minimum} label={label} minimum={minimum} maximum={maximum}
                  values={draft} errors={viewModel.errors} onChange={changeMeasure} />
              ) : null)}
            {!viewModel.singleAccount ? <Text style={[typography.caption, { color: colors.muted }]}>Balance is available when one account is selected.</Text> : null}
          </View>
        ) : null}
      </View>
      {sheet === 'banks' ? (
        <TransactionFilterSelectionSheet title="Select banks" subtitle="Choose one or more banks." options={bankOptions}
          selected={draft.providers} allLabel="All banks" onClose={closeSheet} onConfirm={(providers) => {
            const next = withProviders(draft, viewModel.accounts, providers);
            setScopeNotice(accountKeys.some((key) => !selectedAccountKeys(viewModel.accounts, next).includes(key)));
            viewModel.setFilter(next);
            closeSheet();
          }} />
      ) : null}
      {sheet === 'accounts' ? (
        <TransactionFilterSelectionSheet title="Select accounts" subtitle="Only accounts for the selected banks are shown."
          options={accountOptions} selected={accountKeys} allLabel="All accounts" searchable onClose={closeSheet}
          onConfirm={(keys) => {
            viewModel.setFilter(withAccountKeys(draft, viewModel.accounts, keys));
            setScopeNotice(false);
            closeSheet();
          }} />
      ) : null}
      {sheet === 'period' ? <TransactionPeriodSheet filter={draft} months={transactionMonthOptions(viewModel.accounts, draft)}
        onClose={closeSheet} onConfirm={(next) => { viewModel.setFilter(next); closeSheet(); }} /> : null}
      {sheet === 'category' ? <TransactionFilterCategorySheet selected={draft.category}
        state={viewModel.categoryState} onClose={closeSheet} onSelect={(category) => { viewModel.selectCategory(category); closeSheet(); }} /> : null}
      {sheet === 'sort' ? <TransactionSortSheet sort={draft.sort} singleAccount={viewModel.singleAccount}
        onClose={closeSheet} onConfirm={(sort) => { update({ sort }); closeSheet(); }} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  fields: { gap: spacing.md },
  fieldGroup: { gap: spacing.xs },
  actions: { flexDirection: 'row', gap: spacing.sm },
  secondary: { flex: 1 },
  primary: { flex: 2 },
});