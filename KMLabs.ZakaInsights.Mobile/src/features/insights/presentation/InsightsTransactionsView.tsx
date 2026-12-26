import { useCallback, useState } from 'react';
import { Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { LedgerTransactionRow } from '../../transactions/presentation/components/LedgerTransactionRow';
import type { TransactionRecord } from '../../transactions/models/TransactionRecord';
import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';
import { formatMoney, formatTransactionPeriod } from '../../transactions/viewmodels/transactionFormatting';
import type { InsightFlow } from '../models/FinancialInsights';
import type { InsightsOverviewClient } from '../services/InsightsOverviewClient';

interface Props {
  client: InsightsOverviewClient;
  filter: TransactionFilterState;
  flow?: InsightFlow;
  category?: string;
  merchant?: string;
  onBack: () => void;
  onRecord: (transaction: TransactionRecord) => void;
}

/** A bounded page of the reporting records that contribute to the selected insight. */
export function InsightsTransactionsView({ client, filter, flow, category, merchant, onBack, onRecord }: Props) {
  const { colors } = useAppTheme();
  const [offset, setOffset] = useState(0);
  const load = useCallback((signal: AbortSignal) => client.transactions(filter, flow, category, merchant, offset, signal),
    [client, filter, flow, category, merchant, offset]);
  const state = useLoadBoundary('insight-transactions:' + JSON.stringify([filter, flow, category, merchant, offset]), load);
  const refresh = () => { void state.refresh(); };
  const control = useLoadRefreshControl(state.activity, refresh);
  return <Screen backdrop="home" refreshControl={control} header={<ScreenHeader title={merchant || category || 'Insight transactions'}
    description="The recorded transactions behind this insight." subtitle={formatTransactionPeriod(filter, true)} onBack={onBack} />}>
    <LoadBoundary state={state} loadingLabel="Loading supporting transactions" failureTitle="Couldn’t load transactions"
      empty={state.data?.total === 0} emptyTitle="No matching transactions" emptyMessage="There are no reportable transactions for this selection."
      onRetry={refresh}>
      {state.data ? <View style={{ gap: spacing.sm }}>
        <Text style={[typography.caption, { color: colors.muted }]}>{state.data.offset + 1}–{state.data.offset + state.data.transactions.length} of {state.data.total}</Text>
        {state.data.transactions.map(item => <View key={item.provider + ':' + item.accountNumber + ':' + item.id}>
          <LedgerTransactionRow transaction={item} showDate onPress={() => onRecord(item)} />
          {flow === 'fees' ? <Text style={[typography.caption, { color: colors.muted }]}>Fee contribution: {formatMoney(item.fee)}</Text> : null}
        </View>)}
        <View style={{ flexDirection: 'row', gap: spacing.sm }}>
          <ActionButton label="Previous" variant="secondary" disabled={offset === 0} onPress={() => setOffset(Math.max(0, offset - 50))} />
          <ActionButton label="Next" variant="secondary" disabled={offset + state.data.transactions.length >= state.data.total} onPress={() => setOffset(offset + 50)} />
        </View>
      </View> : null}
    </LoadBoundary>
  </Screen>;
}
