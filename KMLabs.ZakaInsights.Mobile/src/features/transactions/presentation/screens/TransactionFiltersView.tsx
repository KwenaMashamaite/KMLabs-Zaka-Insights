import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionFlow, TransactionFilterState } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionFiltersViewModel } from '../../viewmodels/useTransactionFiltersViewModel';
import { formatMonth } from '../../viewmodels/transactionFormatting';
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

  return <TransactionScreenLayout eyebrow="Transactions" title="Filters" headerAction={{ label: 'Clear', onPress: viewModel.clear }} onBack={() => navigation.goBack()}>
    {viewModel.isLoading && viewModel.accounts.length === 0 ? <TransactionState emptyTitle="No accounts available" emptyCopy="Connect or import an account before filtering transactions." error={viewModel.error} isLoading={viewModel.isLoading} styles={styles} /> : null}
    <View style={styles.section}><Text style={styles.sectionTitle}>Banks</Text><View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 8, marginTop: 10 }}>{viewModel.providers.map((provider) => <Pressable key={provider} onPress={() => update({ provider: viewModel.filter.provider === provider ? undefined : provider })} style={[styles.miniAction, viewModel.filter.provider === provider && { backgroundColor: colors.action }]}><Text style={[styles.miniActionText, viewModel.filter.provider === provider && { color: colors.actionText }]}>{provider}</Text></Pressable>)}</View></View>
    <TransactionField label="Accounts" placeholder="All accounts" styles={styles} value={viewModel.filter.accountNumbers.length ? `${viewModel.filter.accountNumbers.length} selected` : 'All accounts'}><Text style={styles.fieldIcon}>⌄</Text></TransactionField>
    <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 8, marginTop: 9 }}>{viewModel.accounts.filter((account) => !viewModel.filter.provider || account.provider === viewModel.filter.provider).map((account) => { const selected = viewModel.filter.accountNumbers.includes(account.accountNumber); return <Pressable key={`${account.provider}-${account.accountNumber}`} onPress={() => update({ accountNumbers: selected ? viewModel.filter.accountNumbers.filter((number) => number !== account.accountNumber) : [...viewModel.filter.accountNumbers, account.accountNumber] })} style={[styles.miniAction, selected && { backgroundColor: colors.action }]}><Text style={[styles.miniActionText, selected && { color: colors.actionText }]}>{account.name || account.accountNumber}</Text></Pressable>; })}</View>
    <TransactionField label="Month" placeholder="Month" styles={styles} value={formatMonth(viewModel.filter.month)}><Text style={styles.fieldIcon}>⌄</Text></TransactionField>
    <View style={{ flexDirection: 'row', gap: 8, marginTop: 9 }}><Pressable onPress={() => update({ month: shiftMonth(viewModel.filter.month, -1) })} style={[styles.miniAction, { flex: 1 }]}><Text style={styles.miniActionText}>‹ Previous</Text></Pressable><Pressable onPress={() => update({ month: shiftMonth(viewModel.filter.month, 1) })} style={[styles.miniAction, { flex: 1 }]}><Text style={styles.miniActionText}>Next ›</Text></Pressable></View>
    <Text style={styles.helper}>The selected month controls the transaction date range.</Text>
    <TransactionField label="Category" placeholder="Search categories" styles={styles} value={viewModel.filter.category} onChangeText={(value) => update({ category: value })} />
    <TransactionField label="Description" placeholder="Search descriptions" styles={styles} value={viewModel.filter.description} onChangeText={(value) => update({ description: value })} />
    <View style={styles.section}><Text style={styles.sectionTitle}>Flow</Text><View style={styles.tabRow}>{(['All', 'MoneyIn', 'MoneyOut'] as Array<'All' | TransactionFlow>).map((flow) => { const active = flow === 'All' ? !viewModel.filter.flow : viewModel.filter.flow === flow; return <Pressable key={flow} onPress={() => update({ flow: flow === 'All' ? undefined : flow })} style={[styles.tab, active && styles.tabActive]}><Text style={[styles.tabText, active && styles.tabTextActive]}>{flow === 'All' ? 'All' : flow === 'MoneyIn' ? 'Money in' : 'Money out'}</Text></Pressable>; })}</View></View>
    <TransactionField label="Min amount" placeholder="R0" styles={styles} value={viewModel.filter.minimumAmount} onChangeText={(value) => update({ minimumAmount: value })} />
    <TransactionField label="Max amount" placeholder="Any" styles={styles} value={viewModel.filter.maximumAmount} onChangeText={(value) => update({ maximumAmount: value })} />
    <Text style={styles.helper}>Current range · {formatMonth(viewModel.filter.month)}</Text>
    <View style={styles.footerActions}><Pressable onPress={viewModel.clear} style={[styles.button, styles.secondaryButton]}><Text style={styles.secondaryButtonText}>Clear</Text></Pressable><Pressable onPress={() => navigation.replace('Ledger', { filter: viewModel.apply() })} style={[styles.button, styles.primaryButton]}><Text style={styles.primaryButtonText}>Apply filters</Text></Pressable></View>
  </TransactionScreenLayout>;
}

function shiftMonth(month: string, offset: number): string {
  const [year, monthNumber] = month.split('-').map(Number);
  const value = new Date(Date.UTC(year, monthNumber - 1 + offset, 1));
  return `${value.getUTCFullYear()}-${String(value.getUTCMonth() + 1).padStart(2, '0')}`;
}
