import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { Modal, Pressable, Text, TextInput, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionCategoriesViewModel } from '../../viewmodels/useTransactionCategoriesViewModel';
import { TransactionScreenLayout } from '../components/TransactionScreenLayout';
import { TransactionState } from '../components/TransactionState';
import { TransactionTabs } from '../components/TransactionTabs';
import { createTransactionStyles } from '../transactionStyles';

interface TransactionCategoriesViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'TransactionCategories'>;
}

export function TransactionCategoriesView({ client, navigation }: TransactionCategoriesViewProps) {
  const { colors } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useTransactionCategoriesViewModel(client);
  const [isCreateVisible, setCreateVisible] = useState(false);
  return <><TransactionScreenLayout title="Categories" subtitle={`${viewModel.categories.length + viewModel.customCategories.length} transaction categories`} headerAction={{ label: '＋', onPress: () => setCreateVisible(true) }} fixedContent={<View style={[styles.section, { marginTop: 17 }]}><TransactionTabs styles={styles} active="categories" onChange={(tab) => { if (tab === 'transactions') navigation.replace('Ledger'); if (tab === 'overrides') navigation.replace('FutureOverrides'); }} /></View>}>
    <View style={styles.section}><View style={styles.searchShell}><Text style={styles.searchGlyph}>⌕</Text><TextInput onChangeText={viewModel.setSearch} placeholder="Search categories" placeholderTextColor="#777773" style={styles.searchInput} value={viewModel.search} /></View></View>
    {viewModel.isLoading || viewModel.error ? <TransactionState emptyTitle="No categories yet" emptyCopy="Your transaction categories will appear here." error={viewModel.error} isLoading={viewModel.isLoading} onRetry={viewModel.reload} styles={styles} /> : <View style={styles.section}>{viewModel.categories.map((category) => <CategoryItem key={category.id} name={category.name} meta="System category" styles={styles} />)}{viewModel.customCategories.map((category) => <CategoryItem key={`custom-${category.id}`} name={category.name} meta="Custom category" styles={styles} />)}</View>}
  </TransactionScreenLayout><Modal animationType="slide" onRequestClose={() => setCreateVisible(false)} transparent visible={isCreateVisible}><View style={{ backgroundColor: colors.background, flex: 1, justifyContent: 'flex-end' }}><View style={{ backgroundColor: colors.surface, borderColor: colors.softBorder, borderWidth: 1, padding: 20 }}><Text style={styles.sectionTitle}>New category</Text><TextInput autoFocus onChangeText={viewModel.setNewCategoryName} placeholder="Category name" placeholderTextColor={colors.quiet} style={[styles.fieldInput, { borderColor: colors.softBorder, borderRadius: 10, borderWidth: 1, marginTop: 15, paddingHorizontal: 12 }]} value={viewModel.newCategoryName} /><View style={styles.footerActions}><Pressable onPress={() => setCreateVisible(false)} style={[styles.button, styles.secondaryButton]}><Text style={styles.secondaryButtonText}>Cancel</Text></Pressable><Pressable disabled={viewModel.isLoading} onPress={async () => { if (await viewModel.createCategory()) setCreateVisible(false); }} style={[styles.button, styles.primaryButton, viewModel.isLoading && styles.disabledButton]}><Text style={styles.primaryButtonText}>Create</Text></Pressable></View>{viewModel.error ? <Text style={[styles.helper, styles.errorCopy]}>{viewModel.error}</Text> : null}</View></View></Modal></>;
}

function CategoryItem({ name, meta, styles }: { name: string; meta: string; styles: ReturnType<typeof createTransactionStyles> }) {
  return <View style={styles.categoryRow}><View style={styles.categoryIcon}><Text style={styles.categoryIconText}>{name.slice(0, 1).toUpperCase()}</Text></View><Text style={styles.categoryName}>{name}</Text><Text style={styles.categoryMeta}>{meta}</Text><Text style={[styles.actionChevron, { marginLeft: 7 }]}>⋯</Text></View>;
}
