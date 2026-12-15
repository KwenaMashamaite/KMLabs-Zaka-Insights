import { usePreventRemove } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { Budget } from '../models/Budget';
import { BudgetChartType } from '../models/BudgetChartType';
import { BudgetItem } from '../models/BudgetItem';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { clampPercentage, formatCurrency, formatDayMonth, formatLongMonth } from '../viewmodels/budgetFormatting';
import { useBudgetItemDetailsViewModel } from '../viewmodels/useBudgetItemDetailsViewModel';
import { BudgetStackParamList } from './BudgetNavigation';
import { getBudgetKey } from '../viewmodels/useBudgetsOverviewViewModel';
import { BudgetConfirmationSheet } from './components/BudgetConfirmationSheet';
import { createBudgetStyles } from './budgetStyles';
import { BudgetDailySpendView, DailySpendMode } from './components/BudgetDailySpendView';
import { BudgetDetailTabs } from './components/BudgetDetailTabs';
import { BudgetItemActionSheet } from './components/BudgetItemActionSheet';
import { BudgetItemBreakdownView } from './components/BudgetItemBreakdownView';
import { BudgetTransactionList } from './components/BudgetTransactionList';

interface BudgetItemDetailViewProps {
  budget: Budget;
  budgetItem: BudgetItem;
  client: IBudgetsApiClient;
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'BudgetItemDetail'>;
}

export function BudgetItemDetailView({ budget, budgetItem, client, navigation }: BudgetItemDetailViewProps) {
  const { colors } = useAppTheme();
  const model = useBudgetItemDetailsViewModel(client, budget, budgetItem);
  const [actionsVisible, setActionsVisible] = useState(false);
  const [deleteVisible, setDeleteVisible] = useState(false);
  const [removed, setRemoved] = useState(false);
  const [dailyMode, setDailyMode] = useState<DailySpendMode>('bars');
  const [breakdownMode, setBreakdownMode] = useState<BudgetChartType>('bar');
  const item = model.data?.item ?? budgetItem;
  const period = model.data?.budget ?? budget;
  const { isDeleting } = model;
  const refresh = () => { void model.state.refresh(); };
  const refreshControl = useLoadRefreshControl(model.state.activity, refresh);
  const budgetStyles = createBudgetStyles(colors);
  usePreventRemove(isDeleting, () => {});
  useEffect(() => {
    if (removed && !isDeleting) navigation.popTo('Overview', { itemBudgetKey: getBudgetKey(period), removedItemName: item.name });
  }, [isDeleting, item.name, navigation, period, removed]);

  return (
    <Screen refreshControl={refreshControl} header={<ScreenHeader title={item.name} eyebrow="Budgets"
      subtitle={`${formatLongMonth(period.month)} · ${formatDayMonth(item.fromDate ?? period.periodStartDate)} – ${formatDayMonth(item.toDate ?? period.periodEndDate)}`}
      onBack={isDeleting ? undefined : navigation.goBack}
      action={model.editable ? <ActionButton label="Actions" variant="secondary" disabled={isDeleting} onPress={() => setActionsVisible(true)} /> : undefined} />}>
      <View style={styles.stack}>
        {model.state.data !== null ? <ItemSummary item={item} /> : null}
        {model.state.data !== null && item.isSystemGenerated ? (
          <FeedbackNotice title="Managed by ZakaInsights" message="This item can’t be edited or removed." tone="info" compact />
        ) : model.state.data !== null && period.isFinalized ? (
          <FeedbackNotice title="Finalized budget" message="Budget item changes are unavailable." tone="info" compact />
        ) : null}
        {model.data && !item.isSystemGenerated ? (
          <SheetAction icon="category" label="Rules & relationships"
            hint={item.parentBudgetItemName ?? `${item.transactionCategoryName || 'No category'} · ${item.rules.length} ${item.rules.length === 1 ? 'rule' : 'rules'}`}
            onPress={() => navigation.push('BudgetItemRelationships', { budget: period, item, items: model.data?.items ?? [] })} />
        ) : null}
        {model.data && item.isRecurring ? <SheetAction icon="history" label="Spending history" hint="View this recurring item across periods"
          onPress={() => navigation.push('RecurringHistory', { budget: period, item })} /> : null}
        <BudgetDetailTabs active={model.detailView} onChange={model.setDetailView} />
        <LoadBoundary state={model.state} loadingLabel="Loading budget item transactions" failureTitle="Couldn’t load transactions"
          empty={model.state.data === null} emptyTitle="Budget item unavailable"
          emptyMessage="This item is no longer available for the selected period." onRetry={refresh} emptyActionLabel="Back to budgets" onEmptyAction={navigation.goBack}>
          {model.data ? (
            model.detailView === 'transactions' ? (
              <View style={styles.stack}>
                <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Matching transactions</Text>
                <Text style={[typography.caption, { color: colors.muted }]}>
                  {model.series.count} {model.series.count === 1 ? 'transaction' : 'transactions'} · {formatCurrency(model.series.total)} total
                </Text>
                <BudgetTransactionList transactions={model.data.transactions}
                  onOpen={(transaction) => navigation.push('BudgetTransactionDetail', { transaction, itemName: item.name })} />
              </View>
            ) : model.detailView === 'daily' ? (
              <BudgetDailySpendView mode={dailyMode} onModeChange={setDailyMode}
                group={model.group} groups={model.series.breakdown.map(({ name }) => name)} onGroupChange={model.setGroup}
                points={model.composition.points} count={model.composition.count} total={model.composition.total} />
            ) : (
              <BudgetItemBreakdownView chartType={breakdownMode} onChartTypeChange={setBreakdownMode}
                entries={model.series.breakdown} total={model.series.total} />
            )
          ) : null}
        </LoadBoundary>
      </View>
      <BudgetItemActionSheet visible={actionsVisible && model.editable} title={item.name}
        onCancel={() => setActionsVisible(false)} onEdit={() => {
          setActionsVisible(false);
          if (model.data && model.editable) navigation.navigate('BudgetItemForm', { budget: period, budgetItem: item, items: model.data.items });
        }} onDelete={() => { model.clearActionError(); setActionsVisible(false); setDeleteVisible(true); }} />
      <BudgetConfirmationSheet visible={deleteVisible && model.editable} title="Remove budget item" styles={budgetStyles}
        eyebrow={item.name} copy="The budget item and its rules are removed. Imported transactions are not removed."
        busy={isDeleting} error={model.actionError} pendingTitle="Removing budget item…" danger confirmLabel="Remove budget item"
        onCancel={() => { setDeleteVisible(false); model.clearActionError(); }}
        onConfirm={async () => { if (await model.deleteItem(item.id)) { setDeleteVisible(false); setRemoved(true); } }} />
    </Screen>
  );
}

function ItemSummary({ item }: { item: BudgetItem }) {
  const { colors } = useAppTheme();
  const under = item.isMinimumAmount && item.spentAmount < item.amount;
  const over = !item.isMinimumAmount && item.spentAmount > item.amount;
  const percent = item.amount > 0 ? clampPercentage(item.spentAmount / item.amount * 100) : 0;
  const statusText = over ? 'Over this maximum' : under ? 'Below minimum target' : 'Remaining';
  const difference = over ? item.spentAmount - item.amount : Math.max(0, item.amount - item.spentAmount);

  return (
    <View style={styles.stack}>
      <Panel style={styles.stack}>
        <View style={styles.stats}>
          <Stat label={item.isSystemGenerated ? 'Amount' : 'Spent'} value={formatCurrency(item.spentAmount)} />
          {item.isSystemGenerated ? <Stat label="Transactions" value={String(item.transactionCount)} /> : (
            <>
              <Stat label={item.isMinimumAmount ? 'Minimum target' : 'Maximum target'} value={formatCurrency(item.amount)} />
              <Stat label={statusText} value={formatCurrency(difference)} warning={over || under} />
            </>
          )}
        </View>
        {!item.isSystemGenerated ? (
          <View accessibilityRole="progressbar" accessibilityLabel="Spend toward target"
            accessibilityValue={{ min: 0, max: 100, now: Math.round(percent) }}
            style={[styles.track, { backgroundColor: colors.surfaceRaised }]}>
            <View style={[styles.track, { width: `${percent}%`, backgroundColor: over ? colors.error : colors.positive }]} />
          </View>
        ) : null}
      </Panel>
      {over && !item.isSystemGenerated ? (
        <FeedbackNotice title="Over this maximum" message={`Spending is ${formatCurrency(difference)} above the item’s limit.`} tone="warning" compact />
      ) : under && !item.isSystemGenerated ? (
        <FeedbackNotice title="Below minimum target" message={`${formatCurrency(difference)} is still needed to reach the target.`} tone="warning" compact />
      ) : null}
    </View>
  );
}

function Stat({ label, value, warning }: { label: string; value: string; warning?: boolean }) {
  const { colors } = useAppTheme();
  return (
    <View style={styles.stat}>
      <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
      <Text style={[typography.contentHeading, { color: warning ? colors.error : colors.text }]}>{value}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  stats: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  stat: { flexGrow: 1, flexBasis: 99, gap: spacing.xs },
  track: { height: 6, borderRadius: radius.round },
});
