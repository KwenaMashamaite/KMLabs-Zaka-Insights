import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { TextField } from '../../../../shared/components/TextField';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing } from '../../../../theme/layoutTokens';
import { TransactionFlow, TransactionFilterState } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionFiltersViewModel } from '../../viewmodels/useTransactionFiltersViewModel';
import { formatMonth } from '../../viewmodels/transactionFormatting';
import { TransactionDropdownField, TransactionDropdownOption } from '../components/TransactionDropdownField';
import { TransactionState } from '../components/TransactionState';
import { createTransactionStyles } from '../transactionStyles';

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

export function TransactionFiltersView({ client, navigation, filter }: TransactionFiltersViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useTransactionFiltersViewModel(client, filter);
  const update = (change: Partial<TransactionFilterState>) => viewModel.setFilter({ ...viewModel.filter, ...change });
  const accountOptions = viewModel.accounts
    .filter((account) => !viewModel.filter.providers.length || viewModel.filter.providers.includes(account.provider))
    .map((account) => ({ label: `${account.name || account.accountNumber} · ${account.provider}`, value: account.accountNumber }));
  const monthOptions = buildMonthOptions(viewModel.accounts, viewModel.filter.month);

  return (
    <Screen
      header={<ScreenHeader
        eyebrow="Transactions"
        title="Filters"
        onBack={() => navigation.goBack()}
        action={<ActionButton label="Clear" variant="text" onPress={viewModel.clear} />}
      />}
      footer={
        <View style={layout.actions}>
          <ActionButton label="Clear" variant="secondary" onPress={viewModel.clear} style={layout.secondary} />
          <ActionButton label="Apply filters" onPress={() => navigation.replace('Ledger', { filter: viewModel.apply() })} style={layout.primary} />
        </View>
      }
    >
      {viewModel.isLoading && viewModel.accounts.length === 0 ? (
        <TransactionState
          emptyTitle="No accounts available"
          emptyCopy="Connect or import an account before filtering transactions."
          error={viewModel.error}
          isLoading={viewModel.isLoading}
          styles={styles}
        />
      ) : null}
      <View style={layout.fields}>
        <TransactionDropdownField
          sharedControls
          label="Banks"
          options={viewModel.providers.map((provider) => ({ label: provider, value: provider }))}
          selectedValues={viewModel.filter.providers}
          value={viewModel.filter.providers.length ? viewModel.filter.providers.join(', ') : 'All banks'}
          multiple
          onChange={(providers) => update({ providers })}
          styles={styles}
        />
        <TransactionDropdownField
          sharedControls
          label="Accounts"
          options={accountOptions}
          selectedValues={viewModel.filter.accountNumbers}
          value={viewModel.filter.accountNumbers.length ? `${viewModel.filter.accountNumbers.length} selected` : 'All accounts'}
          multiple
          onChange={(accountNumbers) => update({ accountNumbers })}
          styles={styles}
        />
        <TransactionDropdownField
          sharedControls
          label="Month"
          options={monthOptions}
          selectedValues={[viewModel.filter.month]}
          value={formatMonth(viewModel.filter.month)}
          onChange={(values) => update({ month: values[0] ?? viewModel.filter.month })}
          styles={styles}
        />
        <Text style={styles.helper}>Defaults to the current month. Choose a month from your imported statement history.</Text>
        <TextField label="Category" leadingIcon="search" placeholder="Search categories" value={viewModel.filter.category} onChangeText={(category) => update({ category })} />
        <TextField label="Description" leadingIcon="search" placeholder="Search descriptions" value={viewModel.filter.description} onChangeText={(description) => update({ description })} />
        <View style={layout.fields}>
          <Text style={styles.sectionTitle}>Flow</Text>
          <SegmentedTabs
            label="Flow"
            options={flowOptions}
            value={viewModel.filter.flow ?? 'All'}
            onChange={(flow) => update({ flow: flow === 'All' ? undefined : flow })}
          />
        </View>
        <TextField label="Min amount" placeholder="R0" value={viewModel.filter.minimumAmount} onChangeText={(minimumAmount) => update({ minimumAmount })} />
        <TextField label="Max amount" placeholder="Any" value={viewModel.filter.maximumAmount} onChangeText={(maximumAmount) => update({ maximumAmount })} />
        <Text style={styles.helper}>Current range · {formatMonth(viewModel.filter.month)}</Text>
      </View>
    </Screen>
  );
}

function buildMonthOptions(accounts: Array<{ statementMonths: string[] }>, selectedMonth: string): TransactionDropdownOption[] {
  const months = Array.from(new Set([...accounts.flatMap((account) => account.statementMonths ?? []).map((value) => value.slice(0, 7)), selectedMonth])).filter(Boolean).sort((left, right) => right.localeCompare(left));
  return months.map((month) => ({ label: formatMonth(month), value: month }));
}

const layout = StyleSheet.create({
  fields: { gap: spacing.md, marginTop: spacing.md },
  actions: { flexDirection: 'row', gap: spacing.sm },
  secondary: { flex: 1 },
  primary: { flex: 2 },
});
