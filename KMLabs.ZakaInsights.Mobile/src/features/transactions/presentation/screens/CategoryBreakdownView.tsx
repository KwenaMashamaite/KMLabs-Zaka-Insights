import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useEffect, useRef, useState } from 'react';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionRecord } from '../../models/TransactionApiTypes';
import type { CustomTransactionCategory } from '../../models/CustomTransactionCategory';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { ledgerRowKey } from '../../viewmodels/transactionLedgerPresentation';
import { formatMoney, formatMonth } from '../../viewmodels/transactionFormatting';
import { useCategoryBreakdownViewModel } from '../../viewmodels/useCategoryBreakdownViewModel';
import { useTransactionActionSheet } from '../../viewmodels/useTransactionActionSheet';
import { TransactionChangeKind, useTransactionChangeListener } from '../TransactionChanges';
import { CustomCategoryEditor } from '../components/CustomCategoryEditor';
import { transactionLabelFailure } from '../../viewmodels/transactionLabelRules';
import { CategorySpendingBreakdown } from '../components/CategorySpendingBreakdown';
import { TransactionCategoryArtwork } from '../components/TransactionCategoryBadge';
import { LedgerTransactionRow } from '../components/LedgerTransactionRow';
import { TransactionActionSheet } from '../components/TransactionActionSheet';

interface CategoryBreakdownViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'CategoryBreakdown'>;
  category: string;
  month: string;
  routeKey: string;
  customCategory?: CustomTransactionCategory;
  matches?: { provider: string; category: string }[];
}

const sections = [{ value: 'breakdown', label: 'Breakdown' }, { value: 'transactions', label: 'Transactions' }] as const;
const summaryLabels: Record<string, string> = { IN: 'Money in', OUT: 'Money out', FEES: 'Fees' };

export function CategoryBreakdownView({ client, navigation, category, month, routeKey, customCategory, matches }: CategoryBreakdownViewProps) {
  const { colors } = useAppTheme();
  const [management, setManagement] = useState<'edit' | 'delete' | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [deleted, setDeleted] = useState(false);
  const [deleteError, setDeleteError] = useState<string>();
  const deleteFlight = useRef<AbortController | null>(null);
  usePreventRemove(deleting, () => {});
  useEffect(() => () => deleteFlight.current?.abort(), []);
  useEffect(() => { if (deleted && !deleting) navigation.goBack(); }, [deleted, deleting, navigation]);

  function closeDelete() {
    if (deleteFlight.current) return;
    setManagement(null);
    setDeleteError(undefined);
  }

  async function deleteCategory() {
    if (!customCategory || management !== 'delete' || deleteFlight.current) return;
    const request = new AbortController();
    deleteFlight.current = request;
    setDeleting(true);
    setDeleteError(undefined);
    try {
      await client.deleteCustomCategory(customCategory.id, request.signal);
      if (!request.signal.aborted) {
        setManagement(null);
        setDeleted(true);
      }
    } catch (error) {
      if (!request.signal.aborted) setDeleteError(transactionLabelFailure(error, 'delete'));
    } finally {
      deleteFlight.current = null;
      if (!request.signal.aborted) setDeleting(false);
    }
  }

  const viewModel = useCategoryBreakdownViewModel(client, category, month, customCategory ? undefined : matches);
  const { state, transactions, summaries, mode, items, total, chart, reload, updateTransaction } = viewModel;
  const sheet = useTransactionActionSheet(transactions);
  const { finishAction } = sheet;
  const handleChange = useCallback((transaction: TransactionRecord, kind: TransactionChangeKind) => {
    finishAction();
    if (kind === 'category') {
      reload();
    } else {
      updateTransaction(transaction);
    }
  }, [finishAction, reload, updateTransaction]);
  const refreshAfterWrite = useCallback(() => {
    finishAction();
    reload();
  }, [finishAction, reload]);
  useTransactionChangeListener(routeKey, handleChange, refreshAfterWrite);
  const refreshControl = useLoadRefreshControl(state.activity, reload);

  return (
    <Screen backdrop="home" header={<ScreenHeader title={category} description={customCategory ? 'See where you’ve used this category across banks.' : 'See the transactions behind this category total.'}
      action={customCategory ? <ActionButton label="Edit" icon="edit" variant="secondary" disabled={deleting}
        onPress={() => setManagement('edit')} /> : undefined}
      onBack={deleting ? undefined : () => navigation.goBack()} />} refreshControl={deleting ? undefined : refreshControl}>
      <LoadBoundary state={state} loadingLabel="Loading category breakdown" failureTitle="Couldn’t load category"
        empty={false} emptyTitle="No matching transactions"
        emptyMessage="Transactions assigned to this category for the selected period will appear here."
        onRetry={reload}>
        <View style={styles.stack}>
          <Panel style={styles.summaryCard}>
            <View style={styles.summaryHeader}>
              <TransactionCategoryArtwork category={category} icon={customCategory?.icon ?? undefined} />
              <Text style={[styles.month, { color: colors.text }]}>{month === 'all' ? 'All time' : formatMonth(month)}</Text>
              <Text style={[typography.caption, { color: colors.informationText }]}>{customCategory ? 'Custom category' : 'Bank category'}</Text>
            </View>
            <View style={[styles.summaries, { borderColor: colors.softBorder }]}>
              {summaries.map((summary, index) => (
                <View key={summary.name} style={[styles.summary, index > 0 && { borderStartWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }]}>
                  <Text style={[typography.caption, styles.metric, { color: colors.muted }]}>{summaryLabels[summary.name] ?? summary.name}</Text>
                  <Text style={[styles.amount, { color: summary.name === 'OUT' ? colors.informationText : colors.text }]}>
                    {formatMoney(summary.name === 'IN' ? summary.total : Math.abs(summary.total))}
                  </Text>
                </View>
              ))}
            </View>
          </Panel>
          <PanelTabs label="Category detail views" options={[...sections]} value={mode} onChange={viewModel.setMode} />
          {mode === 'breakdown' ? (
            <CategorySpendingBreakdown items={items} total={total} mode={chart} onModeChange={viewModel.setChart} />
          ) : (
            <>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>
                {transactions.length} matching {transactions.length === 1 ? 'transaction' : 'transactions'}
              </Text>
              <View style={styles.rows}>
                {!transactions.length ? <Panel><Text style={[typography.body, { color: colors.muted }]}>
                  No transactions use this category in the selected period.
                </Text></Panel> : null}
                {transactions.map((transaction) => (
                  <LedgerTransactionRow key={ledgerRowKey(transaction)} transaction={transaction} showDate
                    rowRef={(row) => sheet.registerRow(ledgerRowKey(transaction), row)}
                    onPress={() => sheet.open(transaction)} />
                ))}
              </View>
            </>
          )}
          {customCategory ? <ActionButton label="Delete category" variant="danger" onPress={() => setManagement('delete')} /> : null}
        </View>
      </LoadBoundary>
      {management === 'edit' && customCategory ? <CustomCategoryEditor client={client} category={customCategory}
        onClose={() => setManagement(null)} onSaved={(saved) => {
          setManagement(null);
          navigation.setParams({ category: saved.name, customCategory: saved });
        }} /> : null}
      {management === 'delete' && customCategory ? <ConfirmationSheet visible danger busy={deleting}
        title="Delete custom category?" subtitle={customCategory.name} confirmLabel="Delete category"
        onCancel={closeDelete} onConfirm={() => { void deleteCategory(); }}>
        <View style={styles.stack}>
          <FeedbackNotice title="Only the category is removed"
            message="Transactions won’t be deleted. Categories in use can’t be removed." tone="warning" />
          {deleteError ? <FeedbackNotice title={deleteError} compact /> : null}
        </View>
      </ConfirmationSheet> : null}
      {sheet.transaction ? <TransactionActionSheet key={ledgerRowKey(sheet.transaction)} client={client} transaction={sheet.transaction} visible={sheet.visible}
        onClose={() => sheet.close()} onNavigate={(route, transaction, split) => sheet.launch(() => {
          if (route === 'Split') {
            navigation.navigate(route, { transaction, originRouteKey: routeKey, split });
          } else if (route === 'EditName' || route === 'EditDescription' || route === 'ChangeCategory') {
            navigation.navigate(route, { transaction, originRouteKey: routeKey });
          } else {
            navigation.navigate(route, { transaction });
          }
        })}
        onUpdated={(updated, kind) => {
          if (kind !== 'category') {
            viewModel.updateTransaction(updated);
          }
          viewModel.reload();
        }} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  summaryCard: { gap: spacing.sm },
  summaryHeader: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  month: { ...typography.body, fontWeight: '700', flexGrow: 1, flexShrink: 1 },
  summaries: { flexDirection: 'row', borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  summary: { flex: 1, minWidth: 0, paddingHorizontal: spacing.xs, alignItems: 'center', gap: spacing.xs },
  metric: { textAlign: 'center' },
  amount: { ...typography.body, fontWeight: '800', fontVariant: ['tabular-nums'], textAlign: 'center' },
  rows: { gap: spacing.sm },
});
