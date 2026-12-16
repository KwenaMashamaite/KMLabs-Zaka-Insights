import { useCallback, useState } from 'react';
import { View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import { createTransactionFilter, formatMonth } from '../../transactions/viewmodels/transactionFormatting';
import type { AccountIdentity } from '../models/AccountIdentity';
import { maskedPortfolioNumber, portfolioProviderLabel, sameAccount } from '../viewmodels/accountPortfolio';
import { accountStatementHistory, statementLedgerScope } from '../viewmodels/accountStatementHistory';

export function AccountStatementHistoryView({ identity, client, onBack, onPdf, onLedger }: {
  identity: AccountIdentity; client: Pick<ITransactionsApiClient, 'getAccounts'>; onBack: () => void;
  onPdf: (month: string, documentId: number) => void; onLedger: (filter: TransactionFilterState) => void;
}) {
  const [selected, setSelected] = useState<string>();
  const load = useCallback(async (signal: AbortSignal) => {
    const account = (await client.getAccounts(signal)).find((item) => sameAccount(item, identity));
    return account ? { account, statements: accountStatementHistory(account) } : null;
  }, [client, identity]);
  const state = useLoadBoundary('account-statement-history:' + JSON.stringify(identity), load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const statement = state.data?.statements.find(({ month }) => month === selected);
  const subtitle = portfolioProviderLabel(identity.provider) + ' · ' + maskedPortfolioNumber(identity.accountNumber);

  return <Screen backdrop="home" header={<ScreenHeader title="Statement history" subtitle={subtitle} onBack={onBack} />} refreshControl={refreshControl}>
    <LoadBoundary state={state} loadingLabel="Loading statement history" failureTitle="Couldn’t load statement history"
      empty={!state.data?.statements.length} emptyTitle={state.data === null ? 'Account unavailable' : 'No imported statements'}
      emptyMessage="Imported periods will appear when available for this account." onRetry={refresh}>
      <View style={{ gap: spacing.sm }}>
        {state.data?.statements.map((row) => <SheetAction key={row.month} icon="receipt" label={formatMonth(row.month)}
          hint={row.documentId ? 'Original PDF and transactions' : 'Transactions · no retained PDF'} onPress={() => setSelected(row.month)} />)}
      </View>
    </LoadBoundary>
    {selected ? <BottomSheet visible title={formatMonth(selected)} subtitle={subtitle} onClose={() => setSelected(undefined)}>
      {statement ? <>
        {statement.documentId ? <SheetAction icon="receipt" label="View statement PDF" onPress={() => {
          if (!statement.documentId) return;
          setSelected(undefined);
          onPdf(statement.month, statement.documentId);
        }} /> : <FeedbackNotice title="No original file available" message="You can still view transactions imported for this period." tone="info" />}
        <SheetAction icon="chart" label="View transactions" hint="Only this account and statement month" onPress={() => {
          const filter = statementLedgerScope(identity, statement.month, createTransactionFilter(statement.month));
          if (filter) { setSelected(undefined); onLedger(filter); }
        }} />
      </> : <FeedbackNotice title="This statement is no longer available" />}
    </BottomSheet> : null}
  </Screen>;
}
