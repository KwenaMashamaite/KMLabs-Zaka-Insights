import { EmptyState } from '../../../shared/feedback/EmptyState';
import { DashedEmptyState } from 'kmlabs.components.reactnative';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { BudgetItemListCard } from './components/BudgetItemListCard';
import { usePreventRemove } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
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
  const [periodSheetVisible, setPeriodSheetVisible] = useState(false);
  const [finalizeKey, setFinalizeKey] = useState<string | null>(null);
  const [deleteKey, setDeleteKey] = useState<string | null>(null);
  const [spendView, setSpendView] = useWorkspacePosition<SpendView>('breakdownMode', 'budgeted');
  const [chartType, setChartType] = useWorkspacePosition<BudgetChartType>('breakdownChart', 'bar');
  const model = useBudgetsOverviewViewModel(client, savedPeriod?.savedBudgetKey ?? savedPeriod?.itemBudgetKey, savedPeriod?.linkedBudgetKey, savedPeriod?.linkedBudgetRequestId, savedPeriod?.savedBudgetKey ? savedPeriod : undefined);
  const { state, selectedBudget: budget } = model;
  const isMutating = model.isFinalizing || model.isDeleting;
  usePreventRemove(isMutating, () => {});
  const refresh = () => { void model.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const budgets = state.data?.budgets ?? [];
  const allItems = state.data?.items ?? [];
  const items = allItems.filter((item) => !item.isComponent);
  const list = filterBudgetItems(allItems, model.search);
  const noBudgetItems = model.workspaceView === 'budgets' &&
    (model.search.trim() ? filterBudgetItems(allItems, '').length === 0 : list.length === 0);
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
            {deleteKey !== null && budget.isFinalized && model.actionError ? <FeedbackNotice title={model.actionError} compact /> : null}
            <BudgetPeriodCard budget={budget} inline={model.workspaceView === 'health'} disabled={state.activity !== 'idle' || isMutating}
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
                <BudgetAllocationCard budget={budget} items={items} finalizeDisabled={state.activity !== 'idle' || isMutating}
                  onFinalize={canFinalize ? () => {
                    model.clearActionError();
                    setFinalizeKey(getBudgetKey(budget));
                  } : undefined}
                  deleteDisabled={state.activity !== 'idle' || isMutating}
                  onDelete={!budget.isFinalized ? () => {
                    model.clearActionError();
                    setDeleteKey(getBudgetKey(budget));
                  } : undefined} />
                <View style={styles.heading}>
                  <Text accessibilityRole="header" style={[typography.contentHeading, styles.headingLabel, { color: colors.text }]}>Budget items</Text>
                  {!budget.isFinalized ? <ActionButton label="Add item" icon="plus" style={styles.addItem} onPress={addItem} /> : null}
                </View>
                <SearchField accessibilityLabel="Search budget items" placeholder="Search budget items" value={model.search} onChangeText={model.setSearch} />
                {list.length === 0 ? (
                  noBudgetItems ? <DashedEmptyState icon="budgets" title="No budget items yet"
                    message={budget.isFinalized ? 'No items were added to this period.' : 'Use Add item to plan your first expense for this period.'} />
                    : <EmptyState icon="search" title="No matching items" message="Try a different name without changing the period." actionLabel="Clear search" onAction={() => model.setSearch('')} />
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
      {deleteKey !== null ? <BudgetConfirmationSheet busy={model.isDeleting} error={model.actionError}
        pendingTitle="Deleting budget…" danger confirmLabel="Delete budget" title="Delete budget" eyebrow="Budget"
        copy="This removes the budget period and all its items. Your imported transactions aren’t deleted."
        summary={budget ? [{ label: 'Budget period', value: budget.fromMonth === budget.toMonth
          ? formatLongMonth(budget.month) : `${formatLongMonth(budget.fromMonth)} – ${formatLongMonth(budget.toMonth)}` }] : undefined}
        onCancel={() => { setDeleteKey(null); model.clearActionError(); }}
        onConfirm={async () => { if (await model.deletePeriod(deleteKey)) setDeleteKey(null); }}
        styles={budgetStyles} visible={budget !== null && !budget.isFinalized && getBudgetKey(budget) === deleteKey} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  workspaceTabs: { marginBottom: spacing.md },
  stack: { gap: spacing.md },
  heading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  headingLabel: { flexShrink: 1 },
  addItem: { marginStart: 'auto', maxWidth: '100%' },
});
