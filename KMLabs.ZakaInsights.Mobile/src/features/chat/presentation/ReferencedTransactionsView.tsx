import { useCallback } from 'react';
import { View } from 'react-native';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { TransactionSheetAction } from '../../transactions/presentation/components/TransactionSheetAction';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import type { TransactionRecord } from '../../transactions/models/TransactionRecord';
import type { FinancialTransactionReference } from '../models/FinancialChatAnswer';
import { exactChatTransactions, referencedQueries } from '../viewmodels/structuredAnswer';

export function ReferencedTransactionsView({ references, client, onBack, onOpen }: {
  references: FinancialTransactionReference[]; client: Pick<ITransactionsApiClient, 'queryTransactions'>;
  onBack: () => void; onOpen: (record: TransactionRecord) => void;
}) {
  const load = useCallback(async (signal: AbortSignal) => {
    const queries = referencedQueries(references);
    if (!queries.length) return [];
    const result = await client.queryTransactions(queries, signal);
    if (!Array.isArray(result.transactions)) throw new Error('Referenced transactions unavailable.');
    const matched = exactChatTransactions(references, result.transactions);
    return matched.length === references.length ? matched : [];
  }, [client, references]);
  const state = useLoadBoundary('related-transactions:' + JSON.stringify(references), load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  return <Screen backdrop="home" header={<ScreenHeader eyebrow="Chat" title="Referenced transactions" description="Open the transactions linked in this conversation." onBack={onBack} />}
    refreshControl={refreshControl}>
    <LoadBoundary state={state} loadingLabel="Finding referenced transactions" failureTitle="Couldn’t load the referenced transactions"
      empty={!state.data?.length} emptyTitle="Referenced transactions unavailable"
      emptyMessage="The original records could not all be matched. No broader results were opened." onRetry={refresh}>
      <View style={{ gap: spacing.sm }}>
        {state.data?.map((row) => <TransactionSheetAction transaction={row} key={row.provider + '/' + row.id + '/' + row.date} label={row.description || 'Transaction'}
          hint={row.date.slice(0, 10)} onPress={() => onOpen(row)} />)}
      </View>
    </LoadBoundary>
  </Screen>;
}
