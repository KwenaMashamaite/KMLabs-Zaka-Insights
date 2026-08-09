import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionFlow, TransactionFilterState } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionFiltersViewModel } from '../../viewmodels/useTransactionFiltersViewModel';
import { formatMonth } from '../../viewmodels/transactionFormatting';
import { TransactionDropdownField, TransactionDropdownOption } from '../components/TransactionDropdownField';
import { TransactionField } from '../components/TransactionField';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { TransactionState } from '../components/TransactionState';
import { createTransactionStyles } from '../transactionStyles';

interface TransactionFiltersViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Filters'>;
  filter: TransactionFilterState;
}

export function TransactionFiltersView({ client, navigation, filter }: TransactionFiltersViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useTransactionFiltersViewModel(client, filter);
  const update = (change: Partial<TransactionFilterState>) => viewModel.setFilter({ ...viewModel.filter, ...change });
  const accountOptions = viewModel.accounts
    .filter((account) => !viewModel.filter.providers.length || viewModel.filter.providers.includes(account.provider))
    .map((account) => ({ label: `${account.name || account.accountNumber} · ${account.provider}`, value: account.accountNumber }));
  const monthOptions = buildMonthOptions(viewModel.accounts, viewModel.filter.month);

  return <TransactionScreenLayout eyebrow="Transactions" title="Filters" headerAction={{ label: 'Clear', onPress: viewModel.clear }} onBack={() => navigation.goBack()}>
    {viewModel.isLoading && viewModel.accounts.length === 0 ? <TransactionState emptyTitle="No accounts available" emptyCopy="Connect or import an account before filtering transactions." error={viewModel.error} isLoading={viewModel.isLoading} styles={styles} /> : null}
    <View style={styles.section}>
      <TransactionDropdownField label="Banks" options={viewModel.providers.map((provider) => ({ label: provider, value: provider }))} selectedValues={viewModel.filter.providers} value={viewModel.filter.providers.length ? viewModel.filter.providers.join(', ') : 'All banks'} multiple onChange={(providers) => update({ providers })} styles={styles} />
      <TransactionDropdownField label="Accounts" options={accountOptions} selectedValues={viewModel.filter.accountNumbers} value={viewModel.filter.accountNumbers.length ? `${viewModel.filter.accountNumbers.length} selected` : 'All accounts'} multiple onChange={(accountNumbers) => update({ accountNumbers })} styles={styles} />
      <TransactionDropdownField label="Month" options={monthOptions} selectedValues={[viewModel.filter.month]} value={formatMonth(viewModel.filter.month)} onChange={(values) => update({ month: values[0] ?? viewModel.filter.month })} styles={styles} />
      <Text style={styles.helper}>Defaults to the current month. Choose a month from your imported statement history.</Text>
    </View>
    <TransactionField label="Category" placeholder="Search categories" styles={styles} value={viewModel.filter.category} onChangeText={(value) => update({ category: value })}><Text style={styles.fieldIcon}>⌕</Text></TransactionField>
    <TransactionField label="Description" placeholder="Search descriptions" styles={styles} value={viewModel.filter.description} onChangeText={(value) => update({ description: value })}><Text style={styles.fieldIcon}>⌕</Text></TransactionField>
    <View style={styles.section}><Text style={styles.sectionTitle}>Flow</Text><View style={styles.tabRow}>{(['All', 'MoneyIn', 'MoneyOut'] as Array<'All' | TransactionFlow>).map((flow) => { const active = flow === 'All' ? !viewModel.filter.flow : viewModel.filter.flow === flow; return <Pressable key={flow} onPress={() => update({ flow: flow === 'All' ? undefined : flow })} style={[styles.tab, active && styles.tabActive]}><Text style={[styles.tabText, active && styles.tabTextActive]}>{flow === 'All' ? 'All' : flow === 'MoneyIn' ? 'Money in' : 'Money out'}</Text></Pressable>; })}</View></View>
    <TransactionField label="Min amount" placeholder="R0" styles={styles} value={viewModel.filter.minimumAmount} onChangeText={(value) => update({ minimumAmount: value })} />
    <TransactionField label="Max amount" placeholder="Any" styles={styles} value={viewModel.filter.maximumAmount} onChangeText={(value) => update({ maximumAmount: value })} />
    <Text style={styles.helper}>Current range · {formatMonth(viewModel.filter.month)}</Text>
    <View style={styles.footerActions}><Pressable onPress={viewModel.clear} style={[styles.button, styles.secondaryButton]}><Text style={styles.secondaryButtonText}>Clear</Text></Pressable><Pressable onPress={() => navigation.replace('Ledger', { filter: viewModel.apply() })} style={[styles.button, styles.primaryButton]}><Text style={styles.primaryButtonText}>Apply filters</Text></Pressable></View>
  </TransactionScreenLayout>;
}

function buildMonthOptions(accounts: Array<{ statementMonths: string[] }>, selectedMonth: string): TransactionDropdownOption[] {
  const months = Array.from(new Set([...accounts.flatMap((account) => account.statementMonths ?? []).map((value) => value.slice(0, 7)), selectedMonth])).filter(Boolean).sort((left, right) => right.localeCompare(left));
  return months.map((month) => ({ label: formatMonth(month), value: month }));
}
