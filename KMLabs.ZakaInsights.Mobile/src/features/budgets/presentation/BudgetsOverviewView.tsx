import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useFocusEffect } from '@react-navigation/native';
import { useCallback, useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StatusBar, Text, TextInput, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { BudgetChartType } from '../models/BudgetChartType';
import { BudgetWorkspaceView } from '../models/BudgetWorkspaceView';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatCurrency, formatDate } from '../viewmodels/budgetFormatting';
import { useBudgetsOverviewViewModel } from '../viewmodels/useBudgetsOverviewViewModel';
import { BudgetStackParamList } from './BudgetNavigation';
import { createBudgetStyles } from './budgetStyles';
import { BudgetAllocationCard } from './components/BudgetAllocationCard';
import { BudgetBreakdownView } from './components/BudgetBreakdownView';
import { BudgetConfirmationSheet } from './components/BudgetConfirmationSheet';
import { BudgetPeriodSheet } from './components/BudgetPeriodSheet';
import { BudgetWorkspaceTabs } from './components/BudgetWorkspaceTabs';

interface BudgetsOverviewViewProps {
  client: IBudgetsApiClient;
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'Overview'>;
}

export function BudgetsOverviewView({ client, navigation }: BudgetsOverviewViewProps) {
  const { colors, themeMode } = useAppTheme();
  const styles = createBudgetStyles(colors);
  const viewModel = useBudgetsOverviewViewModel(client);
  const [periodSheetVisible, setPeriodSheetVisible] = useState(false);
  const [finalizeVisible, setFinalizeVisible] = useState(false);
  const [breakdownChartType, setBreakdownChartType] = useState<BudgetChartType>('pie');

  useFocusEffect(useCallback(() => {
    void viewModel.reload();
  }, [viewModel.reload]));

  const selectedBudget = viewModel.selectedBudget;
  const canFinalize = Boolean(selectedBudget && !selectedBudget.isFinalized && new Date(selectedBudget.periodEndDate) < new Date());

  return <SafeAreaView edges={['top']} style={{ backgroundColor: colors.background, flex: 1 }}><StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} /><View style={{ backgroundColor: colors.background, flex: 1 }}>
    <View style={styles.header}><View style={styles.headerTitleStack}><Text style={styles.headerEyebrow}>BUDGETS</Text><Text style={styles.headerTitle}>Budgets</Text></View><Pressable accessibilityRole="button" onPress={() => setPeriodSheetVisible(true)} style={styles.monthButton}><Text style={styles.monthButtonText}>{selectedBudget ? formatDate(selectedBudget.month).replace('01 ', '') : 'No salary'}</Text><Text style={styles.monthButtonChevron}>⌄</Text></Pressable></View>
    <BudgetWorkspaceTabs active={viewModel.workspaceView} onChange={(value: BudgetWorkspaceView) => viewModel.setWorkspaceView(value)} styles={styles} />
    {viewModel.error ? <Text style={styles.errorMessage}>{viewModel.error}</Text> : null}
    {viewModel.isLoading ? <View style={{ alignItems: 'center', paddingTop: 28 }}><ActivityIndicator color={colors.text} /></View> : <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
      {selectedBudget ? <BudgetAllocationCard budget={selectedBudget} budgetedAmount={viewModel.budgetedAmount} remainingAmount={viewModel.remainingAmount} styles={styles} /> : <View style={styles.blockedState}><View style={styles.blockedIcon}><Text style={styles.blockedIconText}>!</Text></View><Text style={styles.blockedTitle}>Add a salary first</Text><Text style={styles.blockedCopy}>Create a salary-backed budget period before adding budget items.</Text><Pressable onPress={() => navigation.navigate('BudgetPeriodForm', { budgets: viewModel.budgets })} style={[styles.formButton, styles.formButtonPrimary, { minWidth: 160 }]}><Text style={styles.formButtonText}>Add budget period</Text></Pressable></View>}
      {selectedBudget && viewModel.workspaceView === 'breakdown' ? <BudgetBreakdownView chartType={breakdownChartType} colors={colors} entries={viewModel.breakdownEntries} onChartTypeChange={setBreakdownChartType} styles={styles} title="Budgeted spend" total={viewModel.budgetedAmount} /> : null}
      {selectedBudget && viewModel.workspaceView === 'budgets' ? <><View style={styles.searchRow}><View style={styles.searchBox}><Text style={styles.searchIcon}>⌕</Text><TextInput accessibilityLabel="Search budget items" onChangeText={viewModel.setSearch} placeholder="Search budget items" placeholderTextColor={colors.quiet} style={styles.searchInput} value={viewModel.search} /></View><Pressable accessibilityLabel="Add budget item" disabled={selectedBudget.isFinalized} onPress={() => navigation.navigate('BudgetItemForm', { budget: selectedBudget, items: viewModel.selectedItems })} style={[styles.addButton, selectedBudget.isFinalized && { opacity: 0.4 }]}><Text style={styles.addButtonText}>＋</Text></Pressable></View><View style={styles.listHeading}><Text style={styles.listHeadingText}>{viewModel.filteredItems.length} budget items</Text>{canFinalize ? <Pressable onPress={() => setFinalizeVisible(true)} style={styles.listHeadingButton}><Text style={styles.listHeadingButtonText}>Finalize</Text></Pressable> : selectedBudget.isFinalized ? <Text style={styles.listHeadingText}>Budget finalized</Text> : null}</View>{viewModel.isLoadingItems ? <ActivityIndicator color={colors.text} /> : viewModel.filteredItems.length === 0 ? <View style={styles.emptyPanel}><Text style={styles.emptyTitle}>{viewModel.search.trim() ? 'No budget items found' : 'No budget items yet'}</Text><Text style={styles.emptyCopy}>{viewModel.search.trim() ? 'Try another budget item name.' : 'Add a budget item for the selected salary month.'}</Text></View> : <View style={styles.list}>{viewModel.filteredItems.map((item, index) => { const progress = item.amount > 0 ? Math.min(100, item.spentAmount / item.amount * 100) : 0; const over = !item.isMinimumAmount && item.spentAmount > item.amount; const minimum = item.isMinimumAmount && item.spentAmount < item.amount; return <Pressable key={item.id} onPress={() => navigation.navigate('BudgetItemDetail', { budget: selectedBudget, budgetItem: item, items: viewModel.selectedItems })} style={({ pressed }) => [styles.listRow, index === viewModel.filteredItems.length - 1 && styles.listRowLast, item.isSystemGenerated && styles.systemRow, pressed && styles.listRowPressed]}><View style={styles.listIcon}><Text style={styles.listIconText}>{item.icon?.slice(0, 1).toUpperCase() || '▣'}</Text></View><View style={styles.listCopy}><Text numberOfLines={1} style={styles.listTitle}>{item.name}</Text><Text style={styles.listMeta}>{item.transactionCount} {item.transactionCount === 1 ? 'transaction' : 'transactions'}{item.isRecurring ? ' · Recurring' : ''}</Text><View style={styles.progress}><View style={[styles.progressFill, over && styles.progressFillOver, { width: `${progress}%` }]} /></View>{over ? <Text style={[styles.statusText, styles.statusTextOver]}>Over budget</Text> : minimum ? <Text style={styles.statusText}>Below minimum</Text> : null}</View><View style={styles.listValues}><Text style={styles.listValue}>{formatCurrency(item.spentAmount)}</Text><Text style={styles.listValueMeta}>of {formatCurrency(item.amount)}</Text></View></Pressable>; })}</View>}</> : null}
    </ScrollView>}
    <BudgetPeriodSheet budgets={viewModel.budgets} onAdd={() => { setPeriodSheetVisible(false); navigation.navigate('BudgetPeriodForm', { budgets: viewModel.budgets }); }} onClose={() => setPeriodSheetVisible(false)} onSelect={viewModel.setSelectedBudgetKey} selected={viewModel.selectedBudgetKey} styles={styles} visible={periodSheetVisible} />
    <BudgetConfirmationSheet busy={viewModel.isFinalizing} confirmLabel="Finalize budget" copy="Once finalized, budget items cannot be added, changed, or removed." eyebrow="BUDGET" onCancel={() => setFinalizeVisible(false)} onConfirm={async () => { if (await viewModel.finalize()) { setFinalizeVisible(false); } }} summary={selectedBudget ? [{ label: 'Budgeted', value: formatCurrency(viewModel.budgetedAmount) }, { label: 'Remaining', value: formatCurrency(viewModel.remainingAmount) }] : undefined} title="Finalize budget" styles={styles} visible={finalizeVisible} />
    {viewModel.actionError ? <Text style={styles.errorMessage}>{viewModel.actionError}</Text> : null}
  </View></SafeAreaView>;
}
