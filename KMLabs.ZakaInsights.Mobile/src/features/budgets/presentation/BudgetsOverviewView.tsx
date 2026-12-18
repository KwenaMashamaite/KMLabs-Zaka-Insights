import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { BudgetItemListCard } from './components/BudgetItemListCard';
import { usePreventRemove } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { BudgetChartType } from '../models/BudgetChartType';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatCurrency, formatLongMonth } from '../viewmodels/budgetFormatting';
import { budgetAmounts, filterBudgetItems, SpendView } from '../viewmodels/budgetWorkspaceData';
import { isBudgetPeriodReadOnly } from '../viewmodels/budgetPeriodRules';
import { canFinalizeBudget } from '../viewmodels/budgetMutationRules';
import { getBudgetKey, useBudgetsOverviewViewModel } from '../viewmodels/useBudgetsOverviewViewModel';
import { BudgetStackParamList } from './BudgetNavigation';
import { createBudgetStyles } from './budgetStyles';
import { BudgetAllocationCard } from './components/BudgetAllocationCard';
import { BudgetBreakdownView } from './components/BudgetBreakdownView';
import { BudgetHealthView } from './components/BudgetHealthView';
import { BudgetConfirmationSheet } from './components/BudgetConfirmationSheet';
import { BudgetPeriodCard } from './components/BudgetPeriodCard';
import { BudgetPeriodSheet } from './components/BudgetPeriodSheet';
import { BudgetWorkspaceTabs } from './components/BudgetWorkspaceTabs';

interface BudgetsOverviewViewProps {
  client: IBudgetsApiClient;
  savedPeriod?: BudgetStackParamList['Overview'];
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'Overview'>;
}

export function BudgetsOverviewView({ client, navigation, savedPeriod }: BudgetsOverviewViewProps) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const [periodSheetVisible, setPeriodSheetVisible] = useState(false);
  const [finalizeKey, setFinalizeKey] = useState<string | null>(null);
  const [spendView, setSpendView] = useWorkspacePosition<SpendView>('breakdownMode', 'budgeted');
  const [chartType, setChartType] = useWorkspacePosition<BudgetChartType>('breakdownChart', 'bar');
  const model = useBudgetsOverviewViewModel(client, savedPeriod?.savedBudgetKey ?? savedPeriod?.itemBudgetKey, savedPeriod?.linkedBudgetKey, savedPeriod?.linkedBudgetRequestId, savedPeriod?.savedBudgetKey ? savedPeriod : undefined);
  const { state, selectedBudget: budget } = model;
  usePreventRemove(model.isFinalizing, () => {});
  const refresh = () => { void model.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const budgets = state.data?.budgets ?? [];
  const allItems = state.data?.items ?? [];
  const items = allItems.filter((item) => !item.isComponent);
  const list = filterBudgetItems(allItems, model.search);
  const canFinalize = budget && canFinalizeBudget(budget);
  const amounts = budget ? budgetAmounts(budget, items) : null;
  const budgetStyles = createBudgetStyles(colors);
  const addPeriod = () => navigation.navigate('BudgetPeriodForm', { budgets });
  const addItem = () => {
    if (budget && !budget.isFinalized) navigation.navigate('BudgetItemForm', { budget, items: allItems });
  };

  return (
    <Screen edges={['top', 'left', 'right']} refreshControl={refreshControl}
      header={<ScreenHeader title="Budgets" description="Plan your spending and compare it with actual transactions." />}>
      <View style={styles.workspaceTabs}>
        <BudgetWorkspaceTabs active={model.workspaceView} onChange={model.setWorkspaceView} />
      </View>
      <LoadBoundary state={state} loadingLabel="Loading budget period" failureTitle="Couldn’t load budgets"
        empty={!budget} emptyTitle="Plan a budget period" emptyMessage="Create a period before adding budget items."
        onRetry={refresh} emptyActionLabel="Create budget period" onEmptyAction={addPeriod}>
        {budget ? (
          <View style={styles.stack}>
            <BudgetPeriodCard budget={budget} inline={model.workspaceView === 'health'} disabled={state.activity !== 'idle' || model.isFinalizing}
              expanded={periodSheetVisible} onChoose={() => setPeriodSheetVisible(true)}
              onCreate={model.workspaceView === 'budgets' ? addPeriod : undefined}
              onEdit={model.workspaceView === 'budgets' && !isBudgetPeriodReadOnly(budget)
                ? () => navigation.navigate('BudgetPeriodForm', { budget, budgets }) : undefined} />
            {savedPeriod?.savedBudgetKey === getBudgetKey(budget) && savedPeriod?.savedBudgetMonth ? (
              <FeedbackNotice title={savedPeriod.editedBudget ? 'Budget period updated' : 'Budget period created'}
                message={formatLongMonth(savedPeriod.savedBudgetMonth)} tone="success" compact />
            ) : null}
            {savedPeriod?.itemBudgetKey === getBudgetKey(budget) && savedPeriod?.removedItemName ? (
              <FeedbackNotice title="Budget item removed" message={savedPeriod.removedItemName} tone="success" compact />
            ) : null}
            {savedPeriod?.itemBudgetKey === getBudgetKey(budget) && savedPeriod.savedItemId && savedPeriod.savedItemName ? (
              <FeedbackNotice title="Budget item saved" message={savedPeriod.savedItemName} tone="success" compact
                actionLabel={items.some((item) => item.id === savedPeriod.savedItemId) ? 'View spending' : undefined}
                onAction={() => {
                  const item = items.find((entry) => entry.id === savedPeriod.savedItemId);
                  if (item) navigation.navigate('BudgetItemDetail', { budget, budgetItem: item });
                }} />
            ) : null}
            {model.workspaceView === 'health' ? <BudgetHealthView key={getBudgetKey(budget)} items={items} /> : model.workspaceView === 'breakdown' ? (
              <BudgetBreakdownView budget={budget} items={items} mode={spendView} chartType={chartType}
                onModeChange={setSpendView} onChartTypeChange={setChartType} onShowItems={() => model.setWorkspaceView('budgets')} />
            ) : (
              <>
                <BudgetAllocationCard budget={budget} items={items} />
                <View style={styles.heading}>
                  <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Budget items</Text>
                  {canFinalize ? <ActionButton label="Finalize" variant="text" disabled={state.activity !== 'idle'} onPress={() => {
                    model.clearActionError();
                    setFinalizeKey(getBudgetKey(budget));
                  }} /> : null}
                </View>
                <View style={[styles.searchRow, (width < 350 || fontScale > 1.3) && styles.stacked]}>
                  <View style={styles.search}>
                    <SearchField accessibilityLabel="Search budget items" placeholder="Search budget items" value={model.search} onChangeText={model.setSearch} />
                  </View>
                  {!budget.isFinalized ? <ActionButton label="Add item" onPress={addItem} /> : null}
                </View>
                {list.length === 0 ? (
                  model.search.trim() ? <FeedbackNotice title="No matching items" message="Try a different name without changing the period."
                    tone="info" variant="panel" actionLabel="Clear search" onAction={() => model.setSearch('')} />
                    : <FeedbackNotice title="No budget items yet" message="There are no budget items for this period."
                      tone="info" variant="panel" actionLabel={!budget.isFinalized ? 'Add budget item' : undefined} onAction={addItem} />
                ) : list.map((item) => (
                  <BudgetItemListCard key={item.id} item={item}
                    onPress={() => navigation.navigate('BudgetItemDetail', { budget, budgetItem: item })} />
                ))}
              </>
            )}
          </View>
        ) : null}
      </LoadBoundary>
      <BudgetPeriodSheet budgets={budgets}
        onClose={() => setPeriodSheetVisible(false)} onSelect={(key) => { void model.selectBudget(key); }}
        selected={budget ? getBudgetKey(budget) : ''} visible={periodSheetVisible} />
      <BudgetConfirmationSheet busy={model.isFinalizing} error={model.actionError} pendingTitle="Finalizing budget…" danger confirmLabel="Finalize budget"
        copy="Once finalized, budget items cannot be added, changed, or removed."
        eyebrow="Budget" onCancel={() => { setFinalizeKey(null); model.clearActionError(); }}
        onConfirm={async () => { if (finalizeKey && await model.finalize(finalizeKey)) setFinalizeKey(null); }}
        summary={amounts ? [{ label: 'Budgeted', value: formatCurrency(amounts.budgeted) }, { label: 'Remaining', value: formatCurrency(amounts.remaining) }] : undefined}
        title="Finalize budget" styles={budgetStyles} visible={finalizeKey !== null && budget !== null && getBudgetKey(budget) === finalizeKey} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  workspaceTabs: { marginBottom: spacing.md },
  stack: { gap: spacing.md },
  heading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', columnGap: spacing.sm },
  searchRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  stacked: { flexDirection: 'column', alignItems: 'stretch' },
  search: { flexGrow: 1, flexShrink: 1 },
});
