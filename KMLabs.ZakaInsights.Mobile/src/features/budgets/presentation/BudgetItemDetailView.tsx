import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StatusBar, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { BudgetChartType } from '../models/BudgetChartType';
import { BudgetDetailView } from '../models/BudgetDetailView';
import { BudgetItem } from '../models/BudgetItem';
import { Budget } from '../models/Budget';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { useBudgetItemDetailsViewModel } from '../viewmodels/useBudgetItemDetailsViewModel';
import { formatCurrency, formatDayMonth, formatDate } from '../viewmodels/budgetFormatting';
import { BudgetStackParamList } from './BudgetNavigation';
import { createBudgetStyles } from './budgetStyles';
import { BudgetConfirmationSheet } from './components/BudgetConfirmationSheet';
import { BudgetDailySpendView } from './components/BudgetDailySpendView';
import { BudgetDetailTabs } from './components/BudgetDetailTabs';
import { BudgetItemActionSheet } from './components/BudgetItemActionSheet';
import { BudgetItemBreakdownView } from './components/BudgetItemBreakdownView';
import { BudgetTransactionList } from './components/BudgetTransactionList';

interface BudgetItemDetailViewProps {
  budget: Budget;
  budgetItem: BudgetItem;
  client: IBudgetsApiClient;
  items: BudgetItem[];
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'BudgetItemDetail'>;
}

export function BudgetItemDetailView({ budget, budgetItem, client, items, navigation }: BudgetItemDetailViewProps) {
  const { colors, themeMode } = useAppTheme();
  const styles = createBudgetStyles(colors);
  const viewModel = useBudgetItemDetailsViewModel(client, budgetItem);
  const [actionsVisible, setActionsVisible] = useState(false);
  const [deleteVisible, setDeleteVisible] = useState(false);
  const [dailyChartType, setDailyChartType] = useState<BudgetChartType>('bar');
  const [breakdownChartType, setBreakdownChartType] = useState<BudgetChartType>('pie');
  const progress = budgetItem.amount > 0 ? Math.min(100, budgetItem.spentAmount / budgetItem.amount * 100) : 0;
  const over = !budgetItem.isMinimumAmount && budgetItem.spentAmount > budgetItem.amount;
  const status = over ? `${formatCurrency(budgetItem.spentAmount - budgetItem.amount)} over budget` : budgetItem.isMinimumAmount && budgetItem.spentAmount < budgetItem.amount ? `${formatCurrency(budgetItem.amount - budgetItem.spentAmount)} below minimum` : `${formatCurrency(Math.max(0, budgetItem.amount - budgetItem.spentAmount))} remaining`;
  const editable = !budgetItem.isSystemGenerated && !budget.isFinalized;

  const handleDelete = async () => {
    if (await viewModel.deleteItem()) {
      setDeleteVisible(false);
      navigation.goBack();
    }
  };

  return <SafeAreaView edges={['top']} style={{ backgroundColor: colors.background, flex: 1 }}><StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} /><ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
    <View style={styles.detailHeader}><View style={styles.detailHeaderSide}><Pressable accessibilityLabel="Back" onPress={() => navigation.goBack()}><Text style={styles.backButton}>←</Text></Pressable></View><View style={styles.detailHeaderCenter}><Text style={styles.detailHeaderEyebrow}>{formatDate(budget.month).toUpperCase()}</Text><Text style={styles.detailHeaderTitle}>Budget item</Text></View><View style={styles.detailHeaderSide}>{editable ? <Pressable accessibilityLabel="Budget item actions" onPress={() => setActionsVisible(true)} style={styles.detailHeaderAction}><Text style={styles.detailHeaderActionText}>⋮</Text></Pressable> : null}</View></View>
    <View style={styles.hero}><View style={{ flexDirection: 'row', justifyContent: 'space-between' }}><View><Text style={styles.heroPeriod}>{formatDayMonth(budget.periodStartDate).toUpperCase()} – {formatDayMonth(budget.periodEndDate).toUpperCase()}</Text><Text style={styles.heroName}>{budgetItem.name}</Text></View></View><View style={styles.heroSpendRow}><View><Text style={styles.heroSpendLabel}>{budgetItem.isSystemGenerated ? 'Amount' : 'Spent'}</Text><Text style={styles.heroSpendTarget}>{budgetItem.isSystemGenerated ? 'System budget item' : `of ${formatCurrency(budgetItem.amount)} target`}</Text></View><Text style={styles.heroSpendValue}>{formatCurrency(budgetItem.spentAmount)}</Text></View>{!budgetItem.isSystemGenerated ? <><View style={styles.progress}><View style={[styles.progressFill, over && styles.progressFillOver, { width: `${progress}%` }]} /></View><Text style={[styles.statusText, over && styles.statusTextOver]}>{status}</Text></> : null}<View style={styles.summaryFacts}><View style={styles.summaryFact}><Text style={styles.summaryFactLabel}>Transactions</Text><Text style={styles.summaryFactValue}>{budgetItem.transactionCount}</Text></View>{!budgetItem.isSystemGenerated ? <View style={styles.summaryFact}><Text style={styles.summaryFactLabel}>Target type</Text><Text style={styles.summaryFactValue}>{budgetItem.isMinimumAmount ? 'Minimum' : 'Maximum'}</Text></View> : null}</View></View>
    <View style={styles.ruleCard}><View style={styles.ruleCardHeader}><View><Text style={styles.ruleCardLabel}>{budgetItem.parentBudgetItemId ? 'PARENT BUDGET ITEM' : 'CATEGORY'}</Text><Text style={styles.ruleCardTitle}>{budgetItem.parentBudgetItemName ?? budgetItem.transactionCategoryName ?? (budgetItem.rules.length ? 'Rules' : 'No matching rule')}</Text></View><Pressable onPress={() => viewModel.setRulesVisible(!viewModel.isRulesVisible)} style={styles.ruleCardButton}><Text style={styles.ruleCardButtonText}>{viewModel.isRulesVisible ? 'Hide' : 'View'}</Text></Pressable></View><Text style={styles.ruleCardMeta}>{budgetItem.parentBudgetItemId ? 'Included component' : `${budgetItem.rules.length} rule${budgetItem.rules.length === 1 ? '' : 's'} · ${budgetItem.isRecurring ? 'Recurring' : 'Not recurring'}`}</Text>{viewModel.isRulesVisible ? <View style={{ gap: 7 }}>{budgetItem.transactionCategoryName ? <Text style={styles.ruleCardMeta}>Category · {budgetItem.transactionCategoryName}</Text> : null}{budgetItem.rules.map((rule) => <Text key={`${rule.id}-${rule.provider}-${rule.category}`} style={styles.ruleCardMeta}>{rule.provider ?? 'Any provider'} · {rule.category ?? 'Any category'}{rule.descriptionValue ? ` · ${rule.descriptionValue}` : ''}</Text>)}{budgetItem.components.map((component) => <Text key={component.budgetItemId} style={styles.ruleCardMeta}>{component.isExcluded ? 'Excluded' : 'Included'} · {component.name} · {formatCurrency(component.amount)}</Text>)}</View> : null}</View>
    <BudgetDetailTabs active={viewModel.detailView} onChange={(value: BudgetDetailView) => viewModel.setDetailView(value)} styles={styles} />
    {viewModel.error ? <Text style={styles.errorMessage}>{viewModel.error}</Text> : null}
    {viewModel.isLoading ? <View style={{ alignItems: 'center', paddingTop: 28 }}><ActivityIndicator color={colors.text} /></View> : viewModel.detailView === 'transactions' ? <><Text style={styles.analysisSummary}>{viewModel.transactions.length} transactions · <Text style={styles.analysisSummaryStrong}>{formatCurrency(viewModel.totalSpend)} total spend</Text></Text><BudgetTransactionList styles={styles} transactions={viewModel.transactions} /></> : viewModel.detailView === 'daily' ? <BudgetDailySpendView chartType={dailyChartType} colors={colors} onChartTypeChange={setDailyChartType} points={viewModel.dailySpendPoints} styles={styles} total={viewModel.totalSpend} transactionCount={viewModel.transactions.length} /> : <BudgetItemBreakdownView chartType={breakdownChartType} colors={colors} entries={viewModel.breakdownEntries} onChartTypeChange={setBreakdownChartType} styles={styles} total={viewModel.totalSpend} />}
  </ScrollView><BudgetItemActionSheet onCancel={() => setActionsVisible(false)} onDelete={() => { setActionsVisible(false); setDeleteVisible(true); }} onEdit={() => { setActionsVisible(false); navigation.navigate('BudgetItemForm', { budget, budgetItem, items }); }} styles={styles} title={budgetItem.name} visible={actionsVisible} /><BudgetItemActionSheet deleteError={viewModel.actionError} deleting={viewModel.isDeleting} onCancel={() => setDeleteVisible(false)} onDelete={() => void handleDelete()} showDeleteConfirmation styles={styles} title={budgetItem.name} visible={deleteVisible} /></SafeAreaView>;
}
