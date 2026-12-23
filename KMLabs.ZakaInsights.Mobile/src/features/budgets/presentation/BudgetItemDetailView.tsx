import type { NavigationTabOption } from 'kmlabs.components.reactnative';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useRecordBack } from '../../../application/navigation/useRecordBack';
import type { RecordReturnTab } from '../../../application/navigation/workspaceBack';
import { usePreventRemove } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useCallback, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { TransactionActionSheet } from '../../transactions/presentation/components/TransactionActionSheet';
import { useTransactionChangeListener } from '../../transactions/presentation/TransactionChanges';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import { ledgerRowKey } from '../../transactions/viewmodels/transactionLedgerPresentation';
import { useTransactionActionSheet } from '../../transactions/viewmodels/useTransactionActionSheet';
import { Budget } from '../models/Budget';
import { budgetTransactionLedgerRecord } from '../viewmodels/budgetTransactionLedgerRecord';
import { BudgetChartType } from '../models/BudgetChartType';
import { BudgetItem } from '../models/BudgetItem';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { useBudgetItemSetup } from '../viewmodels/useBudgetItemSetup';
import { useBudgetItemDetailsViewModel } from '../viewmodels/useBudgetItemDetailsViewModel';
import { BudgetStackParamList } from './BudgetNavigation';
import { BudgetItemSetupContent } from './BudgetItemSetupView';
import { BudgetRecurringHistoryContent } from './BudgetRecurringHistoryView';
import type { BudgetHistoryMode } from './BudgetRecurringHistoryView';
import { getBudgetKey } from '../viewmodels/useBudgetsOverviewViewModel';
import { BudgetConfirmationSheet } from './components/BudgetConfirmationSheet';
import { createBudgetStyles } from './budgetStyles';
import { BudgetDailySpendView, DailySpendMode } from './components/BudgetDailySpendView';
import { BudgetDetailTabs } from './components/BudgetDetailTabs';
import { BudgetItemActionSheet } from './components/BudgetItemActionSheet';
import { BudgetItemBreakdownView } from './components/BudgetItemBreakdownView';
import { BudgetItemIcon } from './components/BudgetItemIcon';
import { BudgetItemPeriodSummary } from './components/BudgetItemPeriodSummary';
import { BudgetTransactionList } from './components/BudgetTransactionList';

type BudgetItemPanel = 'overview' | 'rules' | 'history';

interface BudgetItemDetailViewProps {
  budget: Budget;
  budgetItem: BudgetItem;
  client: IBudgetsApiClient;
  transactionClient: ITransactionsApiClient;
  routeKey: string;
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'BudgetItemDetail'>;
  returnTab?: RecordReturnTab;
}

export function BudgetItemDetailView({ budget, budgetItem, client, transactionClient, routeKey, navigation, returnTab }: BudgetItemDetailViewProps) {
  const { colors } = useAppTheme();
  const [actionsVisible, setActionsVisible] = useState(false);
  const [deleteVisible, setDeleteVisible] = useState(false);
  const [removed, setRemoved] = useState(false);
  const [panel, setPanel] = useWorkspacePosition<BudgetItemPanel>('itemPanel', 'overview');
  const [transactionReturnRevision, setTransactionReturnRevision] = useState(0);
  const model = useBudgetItemDetailsViewModel(client, budget, budgetItem, panel === 'overview');
  const [historyMode, setHistoryMode] = useWorkspacePosition<BudgetHistoryMode>('itemHistory', 'periods');
  const [dailyMode, setDailyMode] = useWorkspacePosition<DailySpendMode>('dailyChart', 'bars');
  const [breakdownMode, setBreakdownMode] = useWorkspacePosition<BudgetChartType>('itemChart', 'bar');
  const item = model.data?.item ?? budgetItem;
  const period = model.data?.budget ?? budget;
  const { isDeleting } = model;
  const refresh = model.refresh;
  const records = useMemo(() => (model.transactions.data ?? []).flatMap((row) => {
    const record = budgetTransactionLedgerRecord(row);
    return record ? [record] : [];
  }), [model.transactions.data]);
  const transactionSheet = useTransactionActionSheet(records);
  const { finishAction } = transactionSheet;
  const { refreshAfterMutation } = model;
  const refreshAfterTransactionAction = useCallback(() => {
    finishAction();
    refreshAfterMutation();
    // After reallocation the list can become much shorter (including empty).
    // Reset the scroll viewport, not the budget item or its selected tabs.
    setTransactionReturnRevision((revision) => revision + 1);
  }, [finishAction, refreshAfterMutation]);
  useTransactionChangeListener(routeKey, refreshAfterTransactionAction, refreshAfterTransactionAction);
  const refreshControl = useLoadRefreshControl(
    model.state.activity === 'idle' && panel === 'overview' ? model.transactions.activity : model.state.activity, refresh,
  );
  const budgetStyles = createBudgetStyles(colors);
  usePreventRemove(isDeleting, () => {});
  const goBack = useRecordBack(navigation, returnTab, isDeleting);
  useEffect(() => {
    if (removed && !isDeleting) navigation.popTo('Overview', { itemBudgetKey: getBudgetKey(period), removedItemName: item.name });
  }, [isDeleting, item.name, navigation, period, removed]);

  const panels: NavigationTabOption<BudgetItemPanel>[] = [{
    value: 'overview',
    label: 'Overview',
    panel: model.state.data !== null && item.isSystemGenerated
      ? { tone: 'info', message: 'ZakaInsights manages this budget item for you, so you can’t edit or remove it.' }
      : undefined,
  }];
  if (model.state.data !== null && !item.isSystemGenerated) panels.push({ value: 'rules', label: 'Setup' });
  if (model.state.data !== null && item.isRecurring) panels.push({ value: 'history', label: 'Spending history' });
  const selectedPanel = panels.some(({ value }) => value === panel) ? panel : 'overview';
  const setup = useBudgetItemSetup(client, transactionClient, period, item, selectedPanel === 'rules' && !!model.data);
  const refreshSetup = () => { refresh(); void setup.refresh(); };
  const setupRefreshControl = useLoadRefreshControl(
    model.state.activity === 'idle' ? setup.activity : model.state.activity, refreshSetup,
  );

  function renderWorkspace(content: ReactNode, control = refreshControl) {
    return (
      <Screen key={transactionReturnRevision} refreshControl={control} header={<ScreenHeader title={item.name}
        description={selectedPanel === 'history' ? 'Compare spending across previous budgets.' : selectedPanel === 'rules' ? 'Review this item’s settings and matching rules.' : period.isFinalized ? 'Review final spending and budget transactions for this item.' : 'See how your spending compares with your budget.'}
        titleLeading={<BudgetItemIcon icon={item.icon} />}
        onBack={isDeleting ? undefined : goBack} />}>
        <View style={styles.stack}>
          <PanelTabs<BudgetItemPanel> label="Budget item sections" options={panels} value={selectedPanel} onChange={setPanel} />
          {content}
        </View>
        {selectedPanel === 'overview' && model.detailView === 'transactions' && transactionSheet.transaction ? (
          <TransactionActionSheet key={ledgerRowKey(transactionSheet.transaction)} client={transactionClient}
            transaction={transactionSheet.transaction} visible={transactionSheet.visible}
            onClose={() => transactionSheet.close()} onUpdated={refreshAfterTransactionAction}
            onNavigate={(route, transaction, split) => transactionSheet.launch(() => {
              if (route === 'Split') {
                navigation.push(route, { transaction, originRouteKey: routeKey, split });
              } else if (route === 'EditName' || route === 'EditDescription' || route === 'ChangeCategory') {
                navigation.push(route, { transaction, originRouteKey: routeKey });
              } else {
                navigation.push(route, { transaction });
              }
            })} />
        ) : null}
        <BudgetItemActionSheet visible={actionsVisible && model.editable} title={item.name}
          onCancel={() => setActionsVisible(false)} onEdit={() => {
            setActionsVisible(false);
            if (model.data && model.editable) navigation.navigate('BudgetItemForm', { budget: period, budgetItem: item });
          }} onDelete={() => { model.clearActionError(); setActionsVisible(false); setDeleteVisible(true); }} />
        <BudgetConfirmationSheet visible={deleteVisible && model.editable} title="Remove budget item" styles={budgetStyles}
          eyebrow={item.name} copy="The budget item and its rules are removed. Imported transactions are not removed."
          busy={isDeleting} error={model.actionError} pendingTitle="Removing budget item…" danger confirmLabel="Remove budget item"
          onCancel={() => { setDeleteVisible(false); model.clearActionError(); }}
          onConfirm={async () => { if (await model.deleteItem(item.id)) { setDeleteVisible(false); setRemoved(true); } }} />
      </Screen>
    );
  }

  if (selectedPanel === 'history') {
    return <BudgetRecurringHistoryContent client={client} budget={period} item={item} navigation={navigation}
      mode={historyMode} onModeChange={setHistoryMode} renderWorkspace={renderWorkspace} />;
  }
  if (selectedPanel === 'rules') {
    return renderWorkspace(<LoadBoundary state={model.state} loadingLabel="Loading budget item setup"
      failureTitle="Couldn’t load budget item setup" empty={model.state.data === null}
      emptyTitle="Budget item unavailable" emptyMessage="This item is no longer available for the selected period." onRetry={refreshSetup}>
      {model.data ? <BudgetItemSetupContent budget={period} item={item} client={client} navigation={navigation}
        editable={model.editable} setup={setup} /> : null}
    </LoadBoundary>, setupRefreshControl);
  }
  return renderWorkspace(<>
        {model.state.data !== null ? <BudgetItemPeriodSummary period={period} item={item}
          onOpenActions={model.editable ? () => setActionsVisible(true) : undefined} actionsDisabled={isDeleting} /> : null}
        <BudgetDetailTabs active={model.detailView} onChange={model.setDetailView} />
        <LoadBoundary state={model.state} loadingLabel="Loading budget item" failureTitle="Couldn’t load budget item"
          empty={model.state.data === null} emptyTitle="Budget item unavailable"
          emptyMessage="This item is no longer available for the selected period." onRetry={refresh} emptyActionLabel="Back to budgets" onEmptyAction={goBack}>
          {model.data ? (
            <LoadBoundary state={model.transactions} loadingLabel="Loading budget item transactions" failureTitle="Couldn’t load transactions"
              empty={false} emptyTitle="" emptyMessage="" onRetry={refresh}>
              {model.detailView === 'transactions' ? (
                <View style={styles.stack}>
                  <View style={styles.transactionHeading}>
                    <Text accessibilityRole="header" style={[typography.contentHeading, styles.transactionHeadingTitle, { color: colors.text }]}>Budget transactions</Text>
                    <Text accessibilityLabel={`${model.series.count} budget ${model.series.count === 1 ? 'transaction' : 'transactions'}`}
                      style={[typography.compactLabel, { color: colors.muted }]}>{model.series.count}</Text>
                  </View>
                  <BudgetTransactionList transactions={model.transactions.data ?? []}
                    onOpen={transactionSheet.open} registerRow={transactionSheet.registerRow} />
                </View>
              ) : model.detailView === 'daily' ? (
                <BudgetDailySpendView mode={dailyMode} onModeChange={setDailyMode}
                  group={model.group} groups={model.series.breakdown.map(({ name }) => name)} onGroupChange={model.setGroup}
                  points={model.composition.points} count={model.composition.count} total={model.composition.total}
                  fromDate={item.fromDate ?? period.periodStartDate} toDate={item.toDate ?? period.periodEndDate} itemIcon={item.icon} />
              ) : (
                <BudgetItemBreakdownView chartType={breakdownMode} onChartTypeChange={setBreakdownMode}
                  entries={model.series.breakdown} total={model.series.total} />
              )}
            </LoadBoundary>
          ) : null}
        </LoadBoundary>
  </>);
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  transactionHeading: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  transactionHeadingTitle: { flex: 1, minWidth: 0 },
});
