import { SuccessFeedback } from '../../../shared/feedback/SuccessFeedback';
import { StateText } from '../../../shared/feedback/StateText';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import { errorMessageOf } from '../../../shared/errors/errors';
import { usePreventRemove } from '@react-navigation/native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import type { AccountDetailsClient } from '../services/AccountDetailsClient';
import type { AccountStatementMonth } from '../viewmodels/accountStatementHistory';
import { useCallback, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { AccountBrandRow } from './AccountBrandRow';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import { createTransactionFilter, formatMonth } from '../../transactions/viewmodels/transactionFormatting';
import type { AccountIdentity } from '../models/AccountIdentity';
import { maskedPortfolioNumber, portfolioProviderLabel, sameAccount } from '../viewmodels/accountPortfolio';
import { accountStatementHistory, groupAccountStatements, statementLedgerScope } from '../viewmodels/accountStatementHistory';

export function AccountStatementHistoryView({ identity, client, writer, onBack, onPdf, onLedger }: {
  identity: AccountIdentity; client: Pick<ITransactionsApiClient, 'getAccounts'>; writer: AccountDetailsClient; onBack: () => void;
  onPdf: (month: string, documentId: number) => void; onLedger: (filter: TransactionFilterState) => void;
}) {
  const { colors } = useAppTheme();
  const [selected, setSelected] = useState<string>();
  const [pending, setPending] = useState<AccountStatementMonth>();
  const [busy, setBusy] = useState(false);
  const [failure, setFailure] = useState<string>();
  const [removed, setRemoved] = useState<string>();
  const flight = useRef(false);
  usePreventRemove(busy, () => {});
  const load = useCallback(async (signal: AbortSignal) => {
    const account = (await client.getAccounts(signal)).find((item) => sameAccount(item, identity));
    return account ? { account, statements: accountStatementHistory(account) } : null;
  }, [client, identity]);
  const state = useLoadBoundary('account-statement-history:' + JSON.stringify(identity), load);
  const refresh = () => { if (!flight.current) void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const statement = state.data?.statements.find(({ month }) => month === selected);
  const subtitle = portfolioProviderLabel(identity.provider) + ' · ' + maskedPortfolioNumber(identity.accountNumber);

  async function removeStatement() {
    if (!pending || flight.current) return;
    flight.current = true;
    setBusy(true);
    setFailure(undefined);
    const signal = new AbortController().signal;
    try {
      const current = await load(signal);
      const sameMonth = current?.statements.find(({ month }) => month === pending.month);
      if (!sameMonth || sameMonth.documentId !== pending.documentId || sameMonth.uploadedAtUtc !== pending.uploadedAtUtc) {
        setFailure('The statement changed. Close this confirmation, refresh the list and select the statement again.');
        return;
      }
      await writer.removeStatement(identity, pending.month, signal);
      state.updateData((previous) => previous ? { ...previous, statements: previous.statements.filter(({ month }) => month !== pending.month) } : previous);
      setPending(undefined);
      setRemoved(pending.month);
      void state.refresh();
    } catch (error) {
      setFailure(errorMessageOf(error, 'Couldn’t confirm removal. Refresh before trying again.'));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  return <Screen backdrop="home" header={<ScreenHeader title="Statement history" description="Open transactions and saved statement PDFs." onBack={busy ? undefined : onBack} />} refreshControl={busy ? undefined : refreshControl}>
    {removed ? <SuccessFeedback title="Statement removed" message={formatMonth(removed) + ' was removed from this account.'} onShown={() => setRemoved(undefined)} /> : null}
    <LoadBoundary state={state} loadingLabel="Loading statement history" failureTitle="Couldn’t load statement history"
      empty={!state.data?.statements.length} emptyTitle={state.data === null ? 'Account unavailable' : 'No imported statements'}
      emptyMessage="Imported periods will appear when available for this account." onRetry={refresh}>
      {state.data ? <View style={styles.stack}>
        <Panel style={[styles.card, { borderColor: colors.feedback.info.border }]}>
          <AccountBrandRow identity={identity} name={state.data.account.name || state.data.account.accountType || 'Account'} />
        </Panel>
        {groupAccountStatements(state.data.statements).map(({ year, rows }) => (
          <View style={styles.group} key={year}>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{year}</Text>
            {rows.map((row) => <Panel key={row.month} style={[styles.card, styles.row]} onPress={() => setSelected(row.month)}>
              <AppArtwork name="receipt" size={27} />
              <View style={styles.copy}>
                <Text style={[typography.contentHeading, { color: colors.text }]}>{monthName(row.month)}</Text>
                <Text style={[typography.caption, { color: colors.muted }]}>
                  {row.documentId ? 'Transactions and PDF' : 'Transactions only'}
                </Text>
              </View>
              <ControlIcon name="chevron-right" size={16} color={colors.muted} />
            </Panel>)}
          </View>
        ))}
      </View> : null}
    </LoadBoundary>
    {selected ? <BottomSheet visible title={formatMonth(selected)} subtitle={subtitle} onClose={() => setSelected(undefined)}>
      {statement ? <>
        {statement.documentId ? <SheetAction icon="receipt" label="View statement PDF" onPress={() => {
          if (!statement.documentId) return;
          setSelected(undefined);
          onPdf(statement.month, statement.documentId);
        }} /> : <StateText>The original PDF isn’t available. You can still view this period’s transactions.</StateText>}
        <SheetAction icon="chart" label="View transactions" hint="Only this account and statement month" onPress={() => {
          const filter = statementLedgerScope(identity, statement.month, createTransactionFilter(statement.month));
          if (filter) { setSelected(undefined); onLedger(filter); }
        }} />
        <ActionButton label="Delete statement" variant="danger" disabled={!!state.failure || state.activity !== 'idle'}
          onPress={() => { setSelected(undefined); setFailure(undefined); setPending(statement); }} />
      </> : <EmptyState icon="receipt" title="This statement is no longer available" />}
    </BottomSheet> : null}
    {pending ? <ConfirmationSheet visible title={'Delete ' + formatMonth(pending.month) + ' statement?'} subtitle={subtitle}
      confirmLabel="Delete statement" danger busy={busy}
      onCancel={() => { if (!flight.current) setPending(undefined); }} onConfirm={() => { void removeStatement(); }}>
      <FeedbackNotice title="This can’t be undone" message="This removes imported statement records for this account and month, their associated transactions and any retained statement PDFs. Your displayed balance may change to the latest remaining statement." tone="warning" />
      {failure ? <FeedbackNotice title="Statement removal wasn’t confirmed" message={failure} /> : null}
    </ConfirmationSheet> : null}
  </Screen>;
}

const statementMonthFormat = new Intl.DateTimeFormat('en-ZA', { month: 'long', timeZone: 'UTC' });
const monthName = (value: string) => statementMonthFormat.format(new Date(value + '-01T00:00:00Z'));

const styles = StyleSheet.create({
  stack: { gap: spacing.lg },
  group: { gap: spacing.sm },
  card: { padding: spacing.md },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
});
