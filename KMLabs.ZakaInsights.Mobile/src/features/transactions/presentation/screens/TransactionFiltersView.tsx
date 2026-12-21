import { ErrorNotice } from '../../../../shared/feedback/ErrorNotice';
import { ErrorState } from '../../../../shared/feedback/ErrorState';
import { useState } from 'react';
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { Panel } from '../../../../shared/components/Panel';
import { SearchField } from '../../../../shared/components/SearchField';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { SelectField } from '../../../../shared/components/SelectField';
import { TextLink } from '../../../../shared/components/TextLink';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../../shared/feedback/LoadingSkeleton';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionFlow, TransactionFilterState } from '../../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionFiltersViewModel } from '../../viewmodels/useTransactionFiltersViewModel';
import {
  accountKey, availableAccounts, measureBounds, MeasureField, selectedAccountKeys,
  normalizeTransactionSort, transactionFilterActivity, transactionMonthOptions, withAccountKeys, withProviders,
} from '../../viewmodels/transactionFilterDraft';
import { formatTransactionPeriod } from '../../viewmodels/transactionFormatting';
import { TransactionFilterCategorySheet } from '../components/TransactionFilterCategorySheet';
import { TransactionAmountBounds } from '../components/TransactionAmountBounds';
import { maskedPortfolioNumber, portfolioKindLabel } from '../../../accounts/viewmodels/accountPortfolio';
import { TransactionFilterSelectionSheet, type TransactionFilterOption } from '../components/TransactionFilterSelectionSheet';
import { TransactionFilterGroupRow } from '../components/TransactionFilterGroupRow';
import { useCategoryIconPreferences } from '../CategoryIconPreferences';
import { GroupingHint } from '../components/GroupingCategoryFields';
import { TransactionCategoryArtwork } from '../components/TransactionCategoryBadge';
import { TransactionPeriodSheet } from '../components/TransactionPeriodSheet';

const flowOptions: Array<{ value: 'All' | TransactionFlow; label: string }> = [
  { value: 'All', label: 'All' },
  { value: 'MoneyIn', label: 'Money in' },
  { value: 'MoneyOut', label: 'Money out' },
];

type FilterSheet = 'banks' | 'accounts' | 'period' | 'category';

interface TransactionScopeViewProps {
  client: ITransactionsApiClient;
  filter: TransactionFilterState;
  title?: string;
  eyebrow?: string;
  onCancel: () => void;
  onApply: (filter: TransactionFilterState) => void;
  presentation?: 'page' | 'sheet';
  ledgerSearch?: string;
}

export function TransactionScopeView({ client, filter, title = 'Filter transactions', eyebrow = 'Transactions',
  onCancel, onApply, presentation = 'page', ledgerSearch = '' }: TransactionScopeViewProps) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const isSheet = presentation === 'sheet';
  const [sheet, setSheet] = useState<FilterSheet | null>(null);
  const viewModel = useTransactionFiltersViewModel(client, filter, isSheet, ledgerSearch, sheet === 'category');
  const { iconFor } = useCategoryIconPreferences();
  const [advanced, setAdvanced] = useState(false);
  const [scopeNotice, setScopeNotice] = useState(false);
  const draft = viewModel.filter;
  const refreshControl = useLoadRefreshControl(viewModel.state.activity, () => void viewModel.refresh());
  const ready = viewModel.state.data !== undefined;
  const accountKeys = selectedAccountKeys(viewModel.accounts, draft);
  const bankOptions = viewModel.providers.map((provider) => ({
    value: provider, label: bankProviderPresentation(provider).label, provider,
    description: viewModel.accounts.filter((account) => account.provider === provider).length + ' imported accounts',
  }));
  const accountOptions = availableAccounts(viewModel.accounts, draft.providers).map<TransactionFilterOption>((account) => {
    const kind = portfolioKindLabel(account.kind);
    return {
      value: accountKey(account),
      label: account.name || account.accountType || 'Account',
      description: maskedPortfolioNumber(account.accountNumber),
      group: account.provider,
      accountSection: kind === 'Transactional' ? 'Transaction' : kind === 'Credit' || kind === 'Savings' ? kind : undefined,
    };
  });
  const update = (change: Partial<TransactionFilterState>) => viewModel.setFilter({ ...draft, ...change });
  const changeMeasure = (field: MeasureField, value: string) => update({ [field]: value });
  const closeSheet = () => setSheet(null);
  const apply = () => {
    const next = viewModel.apply();
    if (next) {
      onApply(next);
    }
  };
  const clearBalance = () => viewModel.setFilter(normalizeTransactionSort({
    ...draft, minimumBalance: '', maximumBalance: '',
  }, viewModel.accounts));
  const activity = transactionFilterActivity(draft, viewModel.defaultMonth ?? filter.month);
  const balanceRestriction = !viewModel.singleAccount && Boolean(draft.minimumBalance?.trim() || draft.maximumBalance?.trim());
  const advancedErrors = measureBounds.slice(1).some(([min, max]) => viewModel.errors[min] || viewModel.errors[max]) || balanceRestriction;
  const expanded = advanced || advancedErrors;
  const advancedFields = measureBounds.slice(1).map(([minimum, maximum, label]) => (
    <View key={minimum} style={[styles.advancedField, { borderTopColor: colors.softBorder, borderTopWidth: StyleSheet.hairlineWidth }]}>
      {label === 'Balance' && !viewModel.singleAccount ? <>
        <Text style={[typography.compactLabel, { color: colors.muted }]}>{label}</Text>
        <GroupingHint>Select one account to filter by balance.</GroupingHint>
        {balanceRestriction ? <TextLink label="Clear balance filters" onPress={clearBalance} /> : null}
      </> : <TransactionAmountBounds label={label} compact minimum={minimum} maximum={maximum}
        values={draft} errors={viewModel.errors} onChange={changeMeasure} />}
    </View>
  ));

  const fields = (
      <View style={styles.fields}>
        {!ready && !viewModel.state.failure ? <LoadingSkeleton label="Loading banks and accounts" rows={1} /> : null}
        {viewModel.state.failure ? ready
          ? <ErrorNotice error={viewModel.state.failure} title="Couldn’t refresh filter choices" retained
            busy={viewModel.state.activity !== 'idle'} onRetry={() => void viewModel.refresh()} />
          : <ErrorState error={viewModel.state.failure} title="Couldn’t load filter choices"
            busy={viewModel.state.activity !== 'idle'} onRetry={() => void viewModel.refresh()} />
          : null}
        {isSheet ? <>
          <Panel style={styles.groupCard}>
            <TransactionFilterGroupRow label="Banks" value={draft.providers.length === 1 ? bankProviderPresentation(draft.providers[0]).label
              : draft.providers.length ? draft.providers.length + ' banks' : 'All banks'}
              icon={draft.providers.length === 1 ? <BankProviderIcon provider={draft.providers[0]} size={26} /> : <AppArtwork name="accounts" size={26} />}
              disabled={!ready} onPress={() => setSheet('banks')} />
            <TransactionFilterGroupRow label="Accounts" value={accountKeys.length === 1
              ? '•••• ' + (viewModel.accounts.find((account) => accountKey(account) === accountKeys[0])?.accountNumber.slice(-4) ?? '')
              : accountKeys.length ? accountKeys.length + ' accounts' : 'All accounts'} icon={<AppArtwork name="creditCard" size={26} />}
              separator disabled={!ready} onPress={() => setSheet('accounts')} />
            <TransactionFilterGroupRow label="Period" value={formatTransactionPeriod(draft, true)}
              icon={<AppArtwork name="calendar" size={26} />} separator disabled={!ready} onPress={() => setSheet('period')} />
          </Panel>
          {scopeNotice ? <Text style={[typography.caption, { color: colors.muted }]}>Account selections were updated for the selected banks.</Text> : null}
          {viewModel.errors.period ? <Text style={[typography.caption, { color: colors.error }]}>{viewModel.errors.period}</Text> : null}
          <Panel style={styles.groupCard}>
            <TransactionFilterGroupRow label="Category" value={draft.category || 'Any category'} disabled={!viewModel.categoryScopeReady}
              icon={<TransactionCategoryArtwork category={draft.category || 'Any category'} icon={iconFor(draft.category)} size={26} />}
              onPress={() => setSheet('category')} />
            <View style={{ borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }}>
              <SearchField appearance="embedded" accessibilityLabel="Search transaction descriptions"
                placeholder="Search transaction descriptions" value={draft.description} onChangeText={(description) => update({ description })}
                onClear={() => update({ description: '' })} clearAccessibilityLabel="Clear transaction description" />
            </View>
          </Panel>
        </> : <>
        <SelectField label="Banks (optional)" disabled={!ready} value={draft.providers.length ? draft.providers.join(', ') : 'All banks'} onPress={() => setSheet('banks')} />
        <SelectField label="Accounts (optional)" disabled={!ready} value={accountKeys.length ? accountKeys.length + (accountKeys.length === 1 ? ' account selected' : ' accounts selected') : 'All accounts'} onPress={() => setSheet('accounts')} />
        {scopeNotice ? <Text style={[typography.caption, { color: colors.muted }]}>Account selections were updated for the selected banks.</Text> : null}
        <SelectField label="Period" disabled={!ready} value={formatTransactionPeriod(draft, true)} error={viewModel.errors.period} onPress={() => setSheet('period')} />
        <SelectField label="Category (optional)" disabled={!viewModel.categoryScopeReady}
          expanded={sheet === 'category'} value={draft.category || 'Any category'} onPress={() => setSheet('category')} />
        <TextField label="Description (optional)" placeholder="Any description" value={draft.description} onChangeText={(description) => update({ description })} />
        </>}
        {viewModel.removedCategory ? (
          <Text accessibilityLiveRegion="polite" style={[typography.caption, { color: colors.muted }]}>
            The previous category isn’t available for this selection. Showing any category.
          </Text>
        ) : null}
        <View style={styles.fieldGroup}>
          <Text style={[typography.compactLabel, { color: colors.muted }]}>{isSheet ? 'Money flow' : 'Flow (optional)'}</Text>
          <SegmentedTabs label="Flow (optional)" options={flowOptions} value={draft.flow ?? 'All'}
            onChange={(flow) => update({ flow: flow === 'All' ? undefined : flow })} />
        </View>
        <TransactionAmountBounds label="Amount" compact={isSheet} minimum="minimumAmount" maximum="maximumAmount"
          values={draft} errors={viewModel.errors} onChange={changeMeasure} />
        {isSheet ? <Panel style={styles.groupCard}>
          <TransactionFilterGroupRow label="Advanced filters" icon={<AppArtwork name="filter" size={26} />}
            value={activity.advanced ? activity.advanced + ' active' : undefined} highlightValue={activity.advanced > 0} expanded={expanded}
            onPress={() => setAdvanced(!expanded)} disabled={advancedErrors} />
          {expanded ? <View style={styles.advancedBody}>{advancedFields}</View> : null}
        </Panel> : <View style={styles.actions}>
          <ActionButton label={advanced || advancedErrors ? 'Hide advanced' : 'Advanced'} variant="secondary" style={styles.secondary}
            onPress={() => setAdvanced(!(advanced || advancedErrors))} disabled={advancedErrors} />
          <ActionButton label="Clear draft" variant="secondary" style={styles.secondary} onPress={() => {
            viewModel.clear();
            setScopeNotice(false);
            setAdvanced(false);
          }} />
        </View>}
        {viewModel.errors.scope && !(isSheet && balanceRestriction && viewModel.errors.scope.startsWith('Select one account')) ? (
          <FeedbackNotice title="Check the account selection" message={viewModel.errors.scope} tone="warning"
            actionLabel={draft.minimumBalance || draft.maximumBalance ? 'Clear balance filters' : undefined}
            onAction={clearBalance} />
        ) : null}
        {!isSheet && expanded ? (
          <View style={styles.fields}>
            <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.muted }]}>Advanced filters</Text>
            {measureBounds.slice(1).map(([minimum, maximum, label]) =>
              label !== 'Balance' || viewModel.singleAccount || draft.minimumBalance || draft.maximumBalance ? (
                <TransactionAmountBounds key={minimum} label={label} minimum={minimum} maximum={maximum}
                  values={draft} errors={viewModel.errors} onChange={changeMeasure} />
              ) : null)}
            {!viewModel.singleAccount ? <Text style={[typography.caption, { color: colors.muted }]}>Balance is available when one account is selected.</Text> : null}
          </View>
        ) : null}
      </View>
  );
  const picker = <>
      {sheet === 'banks' ? (
        <TransactionFilterSelectionSheet title="Select banks" subtitle="Choose one or more banks." options={bankOptions}
          selected={draft.providers} allLabel="All banks" onClose={closeSheet} onConfirm={(providers) => {
            const next = withProviders(draft, viewModel.accounts, providers);
            setScopeNotice(accountKeys.some((key) => !selectedAccountKeys(viewModel.accounts, next).includes(key)));
            viewModel.setFilter(normalizeTransactionSort(next, viewModel.accounts));
            closeSheet();
          }} />
      ) : null}
      {sheet === 'accounts' ? (
        <TransactionFilterSelectionSheet title="Select accounts" subtitle="Only accounts for the selected banks are shown."
          options={accountOptions} selected={accountKeys} allLabel="All accounts" searchable onClose={closeSheet}
          onConfirm={(keys) => {
            viewModel.setFilter(normalizeTransactionSort(withAccountKeys(draft, viewModel.accounts, keys), viewModel.accounts));
            setScopeNotice(false);
            closeSheet();
          }} />
      ) : null}
      {sheet === 'period' ? <TransactionPeriodSheet filter={draft} months={transactionMonthOptions(viewModel.accounts, draft)}
        onClose={closeSheet} onConfirm={(next) => { viewModel.setFilter(next); closeSheet(); }} /> : null}
      {sheet === 'category' ? <TransactionFilterCategorySheet selected={draft.category}
        state={viewModel.categoryState} onClose={closeSheet} onSelect={(category) => { viewModel.selectCategory(category); closeSheet(); }} /> : null}
  </>;
  const reset = () => {
    viewModel.clear(); setScopeNotice(false); setAdvanced(false);
  };
  const count = viewModel.resultCount;
  const canApply = ready && Object.keys(viewModel.errors).length === 0;
  const sheetActions = <View style={[styles.actions, (width < 355 || fontScale > 1.3) && { flexDirection: 'column' }]}>
    <ActionButton label="Reset" icon="undo" variant="secondary" disabled={!activity.total} onPress={reset} style={styles.secondary} />
    <ActionButton label="Apply filters" accessibilityLabel={count === undefined ? 'Apply filters' : 'Apply filters, ' + count + ' transactions'}
      trailingContent={count === undefined ? undefined : (color) => <View style={[styles.count, { backgroundColor: color + '18' }]}>
        <Text style={[typography.caption, { color, fontWeight: '700' }]}>{count}</Text>
      </View>}
      disabled={!canApply} onPress={apply} style={styles.primary} />
  </View>;
  if (isSheet) {
    // Only one sheet is mounted. Closing a picker restores the existing filter draft.
    return sheet ? picker : <BottomSheet key="filters" visible title={title} onClose={onCancel} footer={sheetActions}>
      {fields}
    </BottomSheet>;
  }
  return <Screen backdrop="home" refreshControl={refreshControl}
    header={<ScreenHeader eyebrow={eyebrow} title={title} description="Choose what to include, then tap Apply filters to see the results." onBack={onCancel} />}
    footer={<View style={styles.actions}>
      <ActionButton label="Cancel" variant="secondary" onPress={onCancel} style={styles.secondary} />
      <ActionButton label="Apply filters" disabled={!canApply} onPress={apply} style={styles.primary} />
    </View>}>
    {fields}
    {picker}
  </Screen>;
}

const styles = StyleSheet.create({
  fields: { gap: spacing.md },
  fieldGroup: { gap: spacing.xs },
  actions: { flexDirection: 'row', gap: spacing.sm },
  secondary: { flex: 1, minWidth: 0 },
  primary: { flex: 2, minWidth: 0 },
  groupCard: { paddingVertical: 0, gap: 0 },
  advancedBody: { paddingBottom: spacing.sm },
  advancedField: { paddingVertical: spacing.sm, gap: spacing.xs },
  count: { paddingHorizontal: spacing.sm, paddingVertical: 2, borderRadius: radius.lg },
});
