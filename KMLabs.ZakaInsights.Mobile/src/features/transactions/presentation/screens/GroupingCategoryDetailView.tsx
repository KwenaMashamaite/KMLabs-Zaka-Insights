import { useWorkspacePosition } from '../../../../application/navigation/useWorkspacePosition';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useCallback, useMemo, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { summarizeCategoryBreakdown } from '../../viewmodels/derivedCategoryData';
import { ruleSummary } from '../../viewmodels/groupingCategoryDraft';
import { replaceTransaction } from '../../viewmodels/transactionDescriptionChanges';
import { formatMoney, formatMonth } from '../../viewmodels/transactionFormatting';
import { ledgerRowKey } from '../../viewmodels/transactionLedgerPresentation';
import { useGroupingCategoryDetail } from '../../viewmodels/useGroupingCategoryDetail';
import { useTransactionActionSheet } from '../../viewmodels/useTransactionActionSheet';
import { useTransactionChangeListener } from '../TransactionChanges';
import { DerivedCategoryBreakdownChart } from '../components/DerivedCategoryBreakdownChart';
import { GroupingCategoryEditor } from '../components/GroupingCategoryEditor';
import { GroupingCategoryRow } from '../components/GroupingCategoryRow';
import { LedgerTransactionRow } from '../components/LedgerTransactionRow';
import { TransactionActionSheet } from '../components/TransactionActionSheet';

interface GroupingCategoryDetailViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'GroupingCategory'>;
  categoryId: number;
  month: string;
  routeKey: string;
}

const tabs = [{ value: 'setup', label: 'Setup' }, { value: 'transactions', label: 'Transactions' }, { value: 'breakdown', label: 'Breakdown' }] as const;
const chartTabs = [{ value: 'bars', label: 'Bars' }, { value: 'pie', label: 'Pie chart' }] as const;
const totals = [{ name: 'IN', label: 'Money in' }, { name: 'OUT', label: 'Money out' }, { name: 'FEES', label: 'Fees' }];

export function GroupingCategoryDetailView({ client, navigation, categoryId, month, routeKey }: GroupingCategoryDetailViewProps) {
  const { colors } = useAppTheme();
  const state = useGroupingCategoryDetail(client, categoryId, month);
  const data = state.data;
  const category = data?.category;
  const [tab, setTab] = useWorkspacePosition<'setup' | 'transactions' | 'breakdown'>('groupPanel', 'setup');
  const [chart, setChart] = useWorkspacePosition<'bars' | 'pie'>('groupChart', 'bars');
  const [modal, setModal] = useState<'actions' | 'edit' | 'child' | 'rules' | 'remove'>();
  const [removeError, setRemoveError] = useState<string>();
  const [removing, setRemoving] = useState(false);
  const removingRef = useRef(false);
  const actionSheet = useTransactionActionSheet(data?.transactions ?? []);
  const { finishAction } = actionSheet;
  const { refresh, updateData } = state;
  const reload = useCallback(() => { void refresh(); }, [refresh]);
  const refreshControl = useLoadRefreshControl(state.activity, reload);
  const groups = useMemo(() => summarizeCategoryBreakdown(data?.transactions ?? []).items, [data?.transactions]);
  const closeModal = () => { if (!removingRef.current) { setModal(undefined); setRemoveError(undefined); } };
  const openGroup = (id: number) => { navigation.push('GroupingCategory', { categoryId: id, month }); };
  const refreshAfterWrite = useCallback(() => { finishAction(); reload(); }, [finishAction, reload]);
  useTransactionChangeListener(routeKey, (transaction, kind) => {
    finishAction();
    if (kind === 'description') {
      updateData((current) => ({ ...current, transactions: replaceTransaction(current.transactions, transaction) }));
    } else {
      reload();
    }
  }, refreshAfterWrite);

  async function remove() {
    if (removingRef.current) return;
    removingRef.current = true;
    setRemoving(true);
    setRemoveError(undefined);
    try {
      await client.deleteGroupingCategory(categoryId, new AbortController().signal);
      setModal(undefined);
      navigation.goBack();
    } catch (failure) {
      setRemoveError(failure instanceof Error ? failure.message : 'The grouping category could not be removed. Try again.');
    } finally {
      removingRef.current = false;
      setRemoving(false);
    }
  }

  return (
    <Screen refreshControl={refreshControl} header={<ScreenHeader eyebrow="Transactions" title={category?.name ?? 'Grouping category'} description="Review matching transactions and the rules that group them."
      subtitle={formatMonth(month) + ' · Grouping category'} onBack={() => navigation.goBack()}
      titleAction={category ? <ActionButton label="Actions" icon="edit" variant="secondary" onPress={() => setModal('actions')} /> : undefined} />}>
      <LoadBoundary state={state} empty={false} loadingLabel="Loading grouping category" failureTitle="Couldn’t load the grouping category"
        emptyTitle="No category" emptyMessage="" onRetry={reload}>
        {category && data ? (
          <View style={styles.stack}>
            <View style={styles.summary}>
              {totals.map((total) => {
                const value = data.summaries.find((item) => item.name.toUpperCase() === total.name)?.total;
                return (
                  <Panel key={total.name} style={styles.metric}>
                    <Text style={[typography.caption, { color: colors.muted }]}>{total.label}</Text>
                    <Text style={[styles.amount, { color: colors.text }]}>{formatMoney(value ?? (data.transactions.length === 0 ? 0 : undefined))}</Text>
                  </Panel>
                );
              })}
            </View>
            <PanelTabs label="Grouping category views" options={[...tabs]} value={tab} onChange={setTab} />
            {tab === 'setup' ? (
              <>
                {category.parentCategoryId != null ? (
                  <GroupingCategoryRow label={category.parentCategoryName ?? 'Parent category'} description="Parent category"
                    onPress={() => openGroup(category.parentCategoryId!)} />
                ) : null}
                {(category.subcategories ?? []).map((item) => (
                  <GroupingCategoryRow key={'child-' + item.categoryId} label={item.name} description="Subcategory"
                    onPress={() => openGroup(item.categoryId)} />
                ))}
                {(category.components ?? []).map((item) => (
                  <GroupingCategoryRow key={'component-' + item.categoryId} label={item.name}
                    description={item.isExcluded ? 'Excluded component' : 'Included component'} onPress={() => openGroup(item.categoryId)} />
                ))}
                <GroupingCategoryRow label="Effective rules" description="Direct and inherited conditions"
                  onPress={() => setModal('rules')} />
              </>
            ) : tab === 'transactions' ? (
              <>
                <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>
                  {data.transactions.length} matching {data.transactions.length === 1 ? 'transaction' : 'transactions'}
                </Text>
                {data.transactions.length === 0 ? <Text style={[typography.body, { color: colors.muted }]}>No transactions match this group for the period.</Text> : null}
                {data.transactions.map((transaction) => (
                  <LedgerTransactionRow key={ledgerRowKey(transaction)} transaction={transaction} showDate
                    rowRef={(row) => actionSheet.registerRow(ledgerRowKey(transaction), row)} onPress={() => actionSheet.open(transaction)} />
                ))}
              </>
            ) : (
              <>
                <SegmentedTabs label="Breakdown chart" options={[...chartTabs]} value={chart} onChange={setChart} />
                {groups.length ? <DerivedCategoryBreakdownChart items={groups} mode={chart} />
                  : <Text style={[typography.body, { color: colors.muted }]}>There are no matching amounts for this period.</Text>}
              </>
            )}
          </View>
        ) : null}
      </LoadBoundary>
      {category && data && modal === 'actions' ? (
        <BottomSheet visible title="Category actions" subtitle={category.name} onClose={closeModal}>
          <SheetAction icon="edit" label="Edit grouping category" onPress={() => setModal('edit')} />
          <SheetAction icon="category" label="Add subcategory" onPress={() => setModal('child')} />
          <SheetAction icon="alert" label="Remove grouping category" onPress={() => setModal('remove')} />
        </BottomSheet>
      ) : null}
      {category && data && (modal === 'edit' || modal === 'child') ? (
        <GroupingCategoryEditor client={client} categories={data.categories}
          category={modal === 'edit' ? category : undefined} parentId={modal === 'child' ? category.id : undefined}
          onClose={closeModal} onSaved={(saved) => {
            if (saved.id === category.id) {
              updateData((current) => ({ ...current, category: saved, categories: current.categories.map((item) => item.id === saved.id ? saved : item) }));
            }
            closeModal();
            reload();
          }} />
      ) : null}
      {category && data && modal === 'rules' ? (
        <BottomSheet visible title="Effective rules" subtitle={category.name} onClose={closeModal}>
          {data.rules.length === 0 ? <Text style={[typography.body, { color: colors.muted }]}>No effective rules.</Text> : null}
          {data.rules.map((rule) => (
            <GroupingCategoryRow key={rule.id} label={rule.name || 'Matching rule'}
              description={[rule.isExcluded ? 'Excluded' : category.rules?.some((own) => own.id === rule.id) ? 'Direct' : 'Inherited',
                ruleSummary(rule)].filter(Boolean).join(' · ')} />
          ))}
        </BottomSheet>
      ) : null}
      {category && modal === 'remove' ? (
        <ConfirmationSheet visible title="Remove grouping category?"
          subtitle={category.name + '\nRemove this grouping and its matching rules. Imported transactions will not be deleted.'}
          confirmLabel="Remove category" danger busy={removing} onCancel={closeModal} onConfirm={() => void remove()}>
          {removeError ? <FeedbackNotice title="Couldn’t remove the grouping category" message={removeError} /> : null}
        </ConfirmationSheet>
      ) : null}
      {actionSheet.transaction ? (
        <TransactionActionSheet key={ledgerRowKey(actionSheet.transaction)} client={client} transaction={actionSheet.transaction} visible={actionSheet.visible}
          onClose={() => actionSheet.close()} onNavigate={(route, transaction, split) => actionSheet.launch(() => {
            if (route === 'Split') {
              navigation.navigate(route, { transaction, originRouteKey: routeKey, split });
            } else if (route === 'EditName' || route === 'EditDescription' || route === 'ChangeCategory') {
              navigation.navigate(route, { transaction, originRouteKey: routeKey });
            } else {
              navigation.navigate(route, { transaction });
            }
          })} onUpdated={() => reload()} />
      ) : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  summary: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  metric: { flexGrow: 1, flexBasis: 85, gap: spacing.xs },
  amount: { ...typography.body, fontWeight: '800' },
});
