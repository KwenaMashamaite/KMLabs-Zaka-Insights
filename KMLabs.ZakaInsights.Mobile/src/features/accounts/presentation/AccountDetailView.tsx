import { errorMessageOf } from '../../../shared/errors/errors';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { toAppError } from '../../../shared/errors/errors';
import type { AppError } from '../../../shared/errors/AppError';
import { FinancialDataRow as Detail } from '../../../shared/components/FinancialDataRow';
import { usePreventRemove } from '@react-navigation/native';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../shared/components/ConfirmationActions';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { TextField } from '../../../shared/components/TextField';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { TransactionAccount } from '../../transactions/models/TransactionAccount';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import type { AccountIdentity } from '../models/AccountIdentity';
import type { AccountDetailsClient } from '../services/AccountDetailsClient';
import { accountBalanceFields, maskedPortfolioNumber, portfolioKindLabel, portfolioProviderLabel, sameAccount } from '../viewmodels/accountPortfolio';
import { isEligibleCreditAccount } from '../viewmodels/creditUtilization';
import type { CreditAccountIdentity } from '../viewmodels/creditUtilization';

const zar = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });

export function AccountDetailView({ identity, client, writer, onBack, onCredit, onRemoved, onStatements }: {
  identity: AccountIdentity; client: Pick<ITransactionsApiClient, 'getAccounts'>; writer: AccountDetailsClient;
  onStatements: (identity: AccountIdentity) => void;
  onRemoved: (identity: AccountIdentity) => void;
  onBack: () => void; onCredit: (account: CreditAccountIdentity) => void;
}) {
  const { colors } = useAppTheme();
  const [draft, setDraft] = useState<string>();
  const [failure, setFailure] = useState<string>();
  const [saving, setSaving] = useState(false);
  const [removeOpen, setRemoveOpen] = useState(false);
  const [removing, setRemoving] = useState(false);
  const [removeFailed, setRemoveFailed] = useState<AppError>();
  const [removed, setRemoved] = useState(false);
  const inFlight = useRef<AbortController | null>(null);
  useEffect(() => () => inFlight.current?.abort(), []);
  const loader = useCallback(async (signal: AbortSignal) => {
    const rows = await client.getAccounts(signal);
    if (!Array.isArray(rows)) throw new Error('Accounts unavailable.');
    return rows.find((account) => sameAccount(account, identity)) ?? null;
  }, [client, identity]);
  const state = useLoadBoundary(JSON.stringify(identity), loader);
  const refresh = () => { if (!saving && !removing) void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const account = state.data;
  const close = () => { if (!inFlight.current) { setDraft(undefined); setFailure(undefined); } };
  const rename = async () => {
    if (!account || !draft?.trim() || inFlight.current) return;
    const controller = new AbortController();
    inFlight.current = controller;
    setSaving(true);
    setFailure(undefined);
    try {
      const saved = await writer.rename(account, draft, controller.signal);
      if (!controller.signal.aborted) { state.updateData(() => saved); setDraft(undefined); }
    } catch (error) {
      if (!controller.signal.aborted) setFailure(errorMessageOf(error, 'Couldn’t save the account name.'));
    } finally {
      inFlight.current = null;
      if (!controller.signal.aborted) setSaving(false);
    }
  };
  usePreventRemove(removing, () => {});
  const handedOff = useRef(false);
  useEffect(() => {
    if (removed && !removing && !handedOff.current) { handedOff.current = true; onRemoved(identity); }
  }, [identity, onRemoved, removed, removing]);
  const remove = async () => {
    if (!account || inFlight.current || removed) return;
    const controller = new AbortController();
    inFlight.current = controller;
    setRemoving(true);
    setRemoveFailed(undefined);
    try {
      await writer.remove(account, controller.signal);
      if (!controller.signal.aborted) { setRemoved(true); setRemoveOpen(false); }
    } catch (cause) {
      if (!controller.signal.aborted) setRemoveFailed(toAppError(cause));
    } finally {
      inFlight.current = null;
      if (!controller.signal.aborted) setRemoving(false);
    }
  };

  const kind = account ? portfolioKindLabel(account.kind) : '';
  return <Screen backdrop="home" header={<ScreenHeader title={account?.name || 'Account details'}
    description="Review this account’s latest reported balances and details."
    subtitle={account ? portfolioProviderLabel(account.provider) + ' · ' + kind : undefined} onBack={removing ? undefined : onBack} />}
    refreshControl={removing ? undefined : refreshControl}>
    <LoadBoundary state={state} loadingLabel="Loading account" failureTitle="Account unavailable" empty={!account}
      emptyTitle="Account not found" emptyMessage="This account is no longer available among your imported accounts." onRetry={refresh}>
      {account ? <View style={{ gap: spacing.md }}>
        <Panel>
          <Detail separator={false} label="Account number" value={maskedPortfolioNumber(account.accountNumber)} />
          {account.accountType ? <Detail label="Account type" value={account.accountType} /> : null}
          {accountBalanceFields(account).map(({ label, value }) => <Detail key={label} label={label} value={zar.format(value)} emphasized />)}
          {account.statementToDate ? <Detail label="Latest statement" value={account.statementToDate.slice(0, 10)} /> : null}
          {kind === 'Credit' && Number.isFinite(account.creditLimit) ? <Detail label="Credit limit" value={zar.format(account.creditLimit!)} /> : null}
          {kind === 'Credit' && Number.isFinite(account.creditInterestRatePercent) ? <Detail label="Interest rate" value={account.creditInterestRatePercent + '%'} /> : null}
          {kind === 'Savings' && Number.isFinite(account.noticePeriodDays) ? <Detail label="Notice period" value={account.noticePeriodDays + ' days'} /> : null}
        </Panel>
        {isEligibleCreditAccount(account) ? <ActionButton label="Credit utilisation" variant="secondary" onPress={() => onCredit(account)} /> : null}
        <ActionButton label="Statement history" variant="secondary" disabled={removing} onPress={() => onStatements(identity)} />
        <ActionButton label="Edit account" variant="secondary" disabled={removing} onPress={() => setDraft(account.name)} />
        <ActionButton label="Delete imported account" variant="danger" disabled={saving || removing || removed || state.activity !== 'idle' || !!state.failure}
          onPress={() => { setRemoveFailed(undefined); setRemoveOpen(true); }} />
      </View> : null}
    </LoadBoundary>
    {account && removeOpen ? <ConfirmationSheet visible title="Delete imported account?" danger busy={removing}
      subtitle={portfolioProviderLabel(account.provider) + ' · ' + (account.name || 'Account') + ' · ' + maskedPortfolioNumber(account.accountNumber)}
      confirmLabel={removeFailed ? 'Retry deletion' : 'Delete account'}
      onCancel={() => { if (!inFlight.current) setRemoveOpen(false); }} onConfirm={() => { void remove(); }}>
      <FeedbackNotice title="This can’t be undone" tone="warning" message="This removes the imported account, its transactions, retained statement PDFs and related savings data from ZakaInsights. It doesn’t close your bank account." />
      {removeFailed ? <ErrorNotice error={removeFailed} title="Couldn’t confirm removal" detail="The account is still shown. Refresh before trying again." /> : null}
    </ConfirmationSheet> : null}
    {draft !== undefined && account ? <BottomSheet visible title="Edit account" onClose={close} dismissible={!saving}
      footer={<SheetConfirmationAction confirmLabel={failure ? 'Try again' : 'Save name'}
        onConfirm={() => { void rename(); }} busy={saving} confirmDisabled={!draft.trim() || draft.trim() === account.name} />}>
      <TextField label="Account name" value={draft} disabled={saving} onChangeText={(value) => { setDraft(value); setFailure(undefined); }} />
      <Detail label="Bank" value={portfolioProviderLabel(account.provider)} />
      <Detail label="Account number" value={maskedPortfolioNumber(account.accountNumber)} />
      {failure ? <FeedbackNotice title={failure} compact /> : null}
    </BottomSheet> : null}
  </Screen>;
}
