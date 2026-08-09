import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, TextInput, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useFutureOverridesViewModel } from '../../viewmodels/useFutureOverridesViewModel';
import { formatDate } from '../../viewmodels/transactionFormatting';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { TransactionState } from '../components/TransactionState';
import { TransactionTabs } from '../components/TransactionTabs';
import { createTransactionStyles } from '../transactionStyles';

interface FutureOverridesViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'FutureOverrides'>;
}

export function FutureOverridesView({ client, navigation }: FutureOverridesViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useFutureOverridesViewModel(client);
  return <TransactionScreenLayout title="Overrides" subtitle={`${viewModel.rules.length} active future rules`}>
    <View style={styles.section}><TransactionTabs styles={styles} active="overrides" onChange={(tab) => { if (tab === 'transactions') navigation.replace('Ledger'); if (tab === 'categories') navigation.replace('DerivedCategories'); }} /></View>
    <View style={styles.section}><View style={styles.searchShell}><Text style={styles.searchGlyph}>⌕</Text><TextInput onChangeText={viewModel.setSearch} placeholder="Search future overrides" placeholderTextColor="#777773" style={styles.searchInput} value={viewModel.search} /></View></View>
    {viewModel.isLoading || viewModel.error || viewModel.rules.length === 0 ? <TransactionState emptyTitle="No future overrides" emptyCopy="Category rules that apply to future transactions will appear here." error={viewModel.error} isLoading={viewModel.isLoading} onRetry={viewModel.reload} styles={styles} /> : viewModel.rules.map((rule) => <View key={`${rule.provider}-${rule.id}`} style={styles.ruleCard}><Text style={styles.ruleProvider}>{rule.provider} · {formatDate(rule.createdAtUtc)}</Text><Text style={styles.ruleDescription}>{rule.description}</Text><Text style={styles.ruleFlow}>{rule.category} → {rule.overrideCategory}</Text><Pressable disabled={viewModel.isLoading} onPress={() => void viewModel.cancel(rule)} style={styles.ruleCancel}><Text style={styles.ruleCancelText}>Cancel rule</Text></Pressable></View>)}
  </TransactionScreenLayout>;
}
