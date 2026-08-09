import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { Pressable, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useDerivedCategoriesViewModel } from '../../viewmodels/useDerivedCategoriesViewModel';
import { formatMonth, formatMoney } from '../../viewmodels/transactionFormatting';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { TransactionState } from '../components/TransactionState';
import { TransactionSummaryCards } from '../components/TransactionSummaryCards';
import { TransactionTabs } from '../components/TransactionTabs';
import { createTransactionStyles } from '../transactionStyles';

interface DerivedCategoriesViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'DerivedCategories'>;
}

export function DerivedCategoriesView({ client, navigation }: DerivedCategoriesViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useDerivedCategoriesViewModel(client);
  const selected = viewModel.categoryItems.find((item) => item.name === viewModel.selectedCategory);
  return <TransactionScreenLayout title="Categories" subtitle={`${viewModel.categoryItems.length} derived categories`} headerAction={{ label: '＋', onPress: () => navigation.replace('TransactionCategories') }}>
    <View style={styles.section}><TransactionTabs styles={styles} active="categories" onChange={(tab) => { if (tab === 'transactions') navigation.replace('Ledger'); if (tab === 'overrides') navigation.replace('FutureOverrides'); }} /></View>
    <View style={styles.section}><View style={styles.tabRow}><View style={[styles.tab, styles.tabActive]}><Text style={[styles.tabText, styles.tabTextActive]}>Derived categories</Text></View><Pressable onPress={() => navigation.replace('TransactionCategories')} style={styles.tab}><Text style={styles.tabText}>Transaction categories</Text></Pressable></View></View>
    {viewModel.isLoading || viewModel.error ? <TransactionState emptyTitle="No categories yet" emptyCopy="Derived categories appear after transactions are imported." error={viewModel.error} isLoading={viewModel.isLoading} onRetry={viewModel.reload} styles={styles} /> : <>
      <Text style={styles.helper}>{formatMonth(viewModel.month)}</Text>
      {viewModel.categoryItems.map((item) => <Pressable key={item.name} onPress={() => viewModel.selectCategory(item.name)} style={[styles.categoryRow, item.name === viewModel.selectedCategory && { backgroundColor: colors.surfaceRaised, paddingHorizontal: 10 }]}><View style={styles.categoryIcon}><Text style={styles.categoryIconText}>{item.name.slice(0, 1).toUpperCase()}</Text></View><Text style={styles.categoryName}>{item.name}</Text><Text style={styles.categoryMeta}>{item.transactionCount}</Text></Pressable>)}
      {selected ? <View style={styles.selectedPanel}><Text style={styles.selectedTitle}>{selected.name}</Text><Text style={styles.selectedCaption}>{selected.transactionCount} transactions</Text><View style={{ marginTop: 14 }}><TransactionSummaryCards styles={styles} summaries={selected.summaries} /></View><View style={styles.sectionHeader}><Text style={styles.sectionTitle}>Transactions</Text><Pressable onPress={() => navigation.navigate('CategoryBreakdown', { category: selected.name, month: viewModel.month })}><Text style={styles.headerActionText}>Breakdown ›</Text></Pressable></View><Text style={styles.selectedCaption}>Total {formatMoney(selected.summaries.reduce((sum, summary) => sum + summary.total, 0))}</Text></View> : null}
    </>}
  </TransactionScreenLayout>;
}
