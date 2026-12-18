import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useCallback } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { ledgerRowKey } from '../../viewmodels/transactionLedgerPresentation';
import { formatMoney, formatMonth } from '../../viewmodels/transactionFormatting';
import { useCategoryBreakdownViewModel } from '../../viewmodels/useCategoryBreakdownViewModel';
import { useTransactionActionSheet } from '../../viewmodels/useTransactionActionSheet';
import { TransactionChangeKind, useTransactionChangeListener } from '../TransactionChanges';
import { DerivedCategoryBreakdownChart } from '../components/DerivedCategoryBreakdownChart';
import { LedgerTransactionRow } from '../components/LedgerTransactionRow';
import { TransactionActionSheet } from '../components/TransactionActionSheet';

interface CategoryBreakdownViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'CategoryBreakdown'>;
  category: string;
  month: string;
  routeKey: string;
}

const sections = [{ value: 'breakdown', label: 'Breakdown' }, { value: 'transactions', label: 'Transactions' }] as const;
const charts = [{ value: 'bars', label: 'Bars' }, { value: 'pie', label: 'Pie chart' }] as const;
const summaryLabels: Record<string, string> = { IN: 'Money in', OUT: 'Money out', FEES: 'Fees' };

export function CategoryBreakdownView({ client, navigation, category, month, routeKey }: CategoryBreakdownViewProps) {
  const { colors } = useAppTheme();
  const viewModel = useCategoryBreakdownViewModel(client, category, month);
  const { state, transactions, summaries, mode, items, chart, reload, updateTransaction } = viewModel;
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
    <Screen header={<ScreenHeader eyebrow="Transactions" title={category} description="See the transactions behind this category total." subtitle={formatMonth(month) + ' · Derived category'}
      onBack={() => navigation.goBack()} />} refreshControl={refreshControl}>
      <LoadBoundary state={state} loadingLabel="Loading category breakdown" failureTitle="Couldn’t load category"
        empty={transactions.length === 0} emptyTitle="No matching transactions"
        emptyMessage="Transactions assigned to this category for the selected month will appear here."
        onRetry={reload}>
        <View style={styles.stack}>
          <View style={styles.summaries}>
            {summaries.map((summary) => (
              <Panel key={summary.name} style={styles.summary}>
                <Text style={[typography.caption, { color: colors.muted }]}>{summaryLabels[summary.name] ?? summary.name}</Text>
                <Text style={[styles.amount, { color: colors.text }]}>{formatMoney(summary.total)}</Text>
              </Panel>
            ))}
          </View>
          <PanelTabs label="Category detail views" options={[...sections]} value={mode} onChange={viewModel.setMode} />
          {mode === 'breakdown' ? (
            <>
              <SegmentedTabs label="Breakdown chart" options={[...charts]} value={chart} onChange={viewModel.setChart} />
              <DerivedCategoryBreakdownChart items={items} mode={chart} />
            </>
          ) : (
            <>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>
                {transactions.length} matching {transactions.length === 1 ? 'transaction' : 'transactions'}
              </Text>
              <View style={styles.rows}>
                {transactions.map((transaction) => (
                  <LedgerTransactionRow key={ledgerRowKey(transaction)} transaction={transaction} showDate
                    rowRef={(row) => sheet.registerRow(ledgerRowKey(transaction), row)}
                    onPress={() => sheet.open(transaction)} />
                ))}
              </View>
            </>
          )}
        </View>
      </LoadBoundary>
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
  summaries: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  summary: { flexGrow: 1, flexBasis: 85, gap: spacing.xs },
  amount: { ...typography.body, fontWeight: '800' },
  rows: { gap: spacing.sm },
});
