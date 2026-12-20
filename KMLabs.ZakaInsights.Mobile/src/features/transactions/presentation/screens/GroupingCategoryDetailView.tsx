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
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { classifyLoadFailure } from '../../../../shared/feedback/LoadController';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { formatCategoryPeriod } from '../../viewmodels/derivedCategoryData';
import { groupedCategorySpending } from '../../viewmodels/groupingCategoryDetailPresentation';
import { replaceTransaction } from '../../viewmodels/transactionDescriptionChanges';
import { formatMoney } from '../../viewmodels/transactionFormatting';
import { ledgerRowKey, ledgerSummary } from '../../viewmodels/transactionLedgerPresentation';
import { useGroupingCategoryDetail } from '../../viewmodels/useGroupingCategoryDetail';
import { useTransactionActionSheet } from '../../viewmodels/useTransactionActionSheet';
import { useTransactionChangeListener } from '../TransactionChanges';
import { CategorySpendingBreakdown } from '../components/CategorySpendingBreakdown';
import { GroupingCategoryEditor } from '../components/GroupingCategoryEditor';
import { GroupingCategorySetup } from '../components/GroupingCategorySetup';
import { TransactionCategoryArtwork } from '../components/TransactionCategoryBadge';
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
const totals = [{ name: 'in', label: 'Money in' }, { name: 'out', label: 'Money out' }, { name: 'fees', label: 'Fees' }] as const;

export function GroupingCategoryDetailView({ client, navigation, categoryId, month, routeKey }: GroupingCategoryDetailViewProps) {
  const { colors } = useAppTheme();
  const state = useGroupingCategoryDetail(client, categoryId, month);
  const data = state.data;
  const category = data?.category;
  const [tab, setTab] = useWorkspacePosition<'setup' | 'transactions' | 'breakdown'>('groupPanel', 'setup');
  const [chart, setChart] = useWorkspacePosition<'bars' | 'pie'>('groupChart', 'bars');
  const [rulesExpanded, setRulesExpanded] = useWorkspacePosition('groupRulesExpanded', true);
  const [modal, setModal] = useState<'actions' | 'edit' | 'child' | 'remove'>();
  const [removeError, setRemoveError] = useState<string>();
  const [removing, setRemoving] = useState(false);
  const removingRef = useRef(false);
  const actionSheet = useTransactionActionSheet(data?.transactions ?? []);
  const { finishAction } = actionSheet;
  const { refresh, updateData } = state;
  const reload = useCallback(() => { void refresh(); }, [refresh]);
  const refreshControl = useLoadRefreshControl(state.activity, reload);
  const spending = useMemo(() => groupedCategorySpending(data?.transactions ?? []), [data?.transactions]);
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
      setRemoveError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      removingRef.current = false;
      setRemoving(false);
    }
  }

  return (
    <Screen backdrop="home" refreshControl={refreshControl}
      header={<ScreenHeader title={category?.name ?? 'Category group'} description="Review the rules and transactions in this group."
        onBack={() => navigation.goBack()} />}>
      <LoadBoundary state={state} empty={false} loadingLabel="Loading category group" failureTitle="Couldn’t load the category group"
        emptyTitle="No category" emptyMessage="" onRetry={reload}>
        {category && data ? (
          <View style={styles.stack}>
            <Panel variant="selected" style={styles.summaryCard}>
              <View style={styles.summaryHeader}>
                <View style={styles.identity}>
                  <TransactionCategoryArtwork category={category.name} icon={category.icon} />
                  <View style={styles.identityCopy}>
                    <Text style={[typography.contentHeading, { color: colors.text }]}>{formatCategoryPeriod(month)}</Text>
                    <Text style={[typography.caption, { color: colors.informationText }]}>Category group</Text>
                  </View>
                </View>
                <ActionButton label="Actions" icon="edit" variant="secondary" onPress={() => setModal('actions')} />
              </View>
              <View style={[styles.summary, { borderColor: colors.softBorder }]}>
                {totals.map((total, index) => {
                  const value = ledgerSummary(data.summaries, total.name)?.total ?? (data.transactions.length === 0 ? 0 : undefined);
                  return <View key={total.name} style={[styles.metric, index > 0 && styles.metricDivider, { borderColor: colors.softBorder }]}>
                    <Text style={[typography.caption, styles.metricLabel, { color: colors.muted }]}>{total.label}</Text>
                    <Text style={[styles.amount, { color: colors.text }]}>
                      {formatMoney(value != null && total.name !== 'in' ? Math.abs(value) : value)}
                    </Text>
                  </View>;
                })}
              </View>
            </Panel>
            <PanelTabs label="Grouping category views" options={tabs} value={tab} onChange={setTab} />
            {tab === 'setup' ? (
              <GroupingCategorySetup key={category.id} group={category} groups={data.categories} rules={data.rules}
                expanded={rulesExpanded} onToggleRules={() => setRulesExpanded((value) => !value)} onOpenGroup={openGroup} />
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
              <CategorySpendingBreakdown items={spending.items} total={spending.total} totalLabel="Money out"
                mode={chart} onModeChange={setChart} />
            )}
          </View>
        ) : null}
      </LoadBoundary>
      {category && data && modal === 'actions' ? (
        <BottomSheet visible title="Category actions" subtitle={category.name} onClose={closeModal}>
          <SheetAction icon="edit" label="Edit category group" onPress={() => setModal('edit')} />
          <SheetAction icon="category" label="Add subcategory" onPress={() => setModal('child')} />
          <SheetAction icon="alert" label="Remove category group" onPress={() => setModal('remove')} />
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
      {category && modal === 'remove' ? (
        <ConfirmationSheet visible title="Remove category group?"
          subtitle={category.name + '\nRemove this grouping and its matching rules. Imported transactions will not be deleted.'}
          confirmLabel="Remove category" danger busy={removing} onCancel={closeModal} onConfirm={() => void remove()}>
          {removeError ? <FeedbackNotice title="Couldn’t remove the category group" message={removeError} /> : null}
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
  summaryCard: { gap: spacing.md },
  summaryHeader: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: spacing.sm },
  identity: { flexDirection: 'row', alignItems: 'center', flexGrow: 1, flexShrink: 1, minWidth: 0, gap: spacing.sm },
  identityCopy: { flexShrink: 1, gap: spacing.xs },
  summary: { flexDirection: 'row', borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  metric: { flex: 1, minWidth: 0, alignItems: 'center', paddingHorizontal: spacing.xs, gap: spacing.xs },
  metricLabel: { textAlign: 'center' },
  metricDivider: { borderStartWidth: StyleSheet.hairlineWidth },
  amount: { ...typography.body, fontWeight: '800', fontVariant: ['tabular-nums'], textAlign: 'center' },
});
