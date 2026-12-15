import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useCallback } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionFilterState, TransactionSummary } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { formatMoney, formatTransactionPeriod } from '../../viewmodels/transactionFormatting';
import { ledgerSummary } from '../../viewmodels/transactionLedgerPresentation';
import { loadTransactionLedger } from '../../viewmodels/loadTransactionLedger';

interface TransactionLedgerSummaryViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Summary'>;
  filter: TransactionFilterState;
  summaries: TransactionSummary[];
  searchActive: boolean;
}

export function TransactionLedgerSummaryView({ client, navigation, filter, summaries, searchActive }: TransactionLedgerSummaryViewProps) {
  const { colors } = useAppTheme();
  const load = useCallback(async (signal: AbortSignal) => {
    const result = await loadTransactionLedger(client, filter, filter, signal, undefined);
    return result.summaries;
  }, [client, filter]);
  const { refresh, ...snapshot } = useLoadBoundary(JSON.stringify(filter), load);
  const refreshControl = useLoadRefreshControl(snapshot.activity === 'initial' ? 'refresh' : snapshot.activity, () => void refresh());
  const currentSummaries = snapshot.data ?? summaries;
  const state = { ...snapshot, data: currentSummaries };
  const moneyOut = ledgerSummary(currentSummaries, 'out');
  const categories = [...(moneyOut?.items ?? [])].sort((a, b) => Math.abs(b.amount) - Math.abs(a.amount)).slice(0, 3);

  return (
    <Screen backdrop="home" header={<ScreenHeader title="Summary" subtitle={formatTransactionPeriod(filter, true) + ' · Active ledger filters'} onBack={() => navigation.goBack()} />} refreshControl={refreshControl}>
      <LoadBoundary state={state} empty={currentSummaries.length === 0}
        loadingLabel="Loading summary" failureTitle="Couldn’t load summary"
        emptyTitle="No summary available" emptyMessage="Choose a period with imported transactions to see its summary."
        onRetry={() => void refresh()} refreshingLabel="Refreshing summary…">
        <View style={styles.content}>
          {searchActive ? <Text style={[typography.caption, { color: colors.muted }]}>Description search applies to the ledger list.</Text> : null}
          {(['in', 'out', 'fees'] as const).map((key) => {
            const summary = ledgerSummary(currentSummaries, key);
            const label = key === 'in' ? 'Money in' : key === 'out' ? 'Money out' : 'Fees';
            return (
              <Panel key={key} style={styles.total}>
                <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
                <Text style={[styles.value, { color: key === 'in' ? colors.positive : colors.text }]}>{formatMoney(summary?.total)}</Text>
              </Panel>
            );
          })}
          {categories.length > 0 ? (
            <Panel style={styles.categories}>
              <Text accessibilityRole="header" style={[styles.heading, { color: colors.text }]}>Top spending categories</Text>
              {categories.map((item, index) => (
                <View key={item.name + index} style={[styles.category, { borderColor: colors.softBorder }]}>
                  <Text style={[styles.categoryName, { color: colors.text }]}>{item.name || 'Uncategorised'}</Text>
                  <Text style={[styles.categoryValue, { color: colors.text }]}>{formatMoney(item.amount)}</Text>
                </View>
              ))}
            </Panel>
          ) : null}
        </View>
      </LoadBoundary>
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.md },
  total: { gap: spacing.xs },
  value: { ...typography.heading, fontSize: 24, lineHeight: 30 },
  categories: { gap: spacing.sm },
  heading: { ...typography.body, fontWeight: '800' },
  category: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  categoryName: { ...typography.body, flex: 1 },
  categoryValue: { ...typography.body, fontWeight: '800' },
});