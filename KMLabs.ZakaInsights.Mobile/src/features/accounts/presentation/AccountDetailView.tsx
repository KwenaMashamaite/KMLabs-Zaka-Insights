import { useCallback, useEffect, useRef, useState } from 'react';
import { Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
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

export function AccountDetailView({ identity, client, writer, onBack, onCredit }: {
  identity: AccountIdentity; client: Pick<ITransactionsApiClient, 'getAccounts'>; writer: AccountDetailsClient;
  onBack: () => void; onCredit: (account: CreditAccountIdentity) => void;
}) {
  const { colors } = useAppTheme();
  const [draft, setDraft] = useState<string>();
  const [failure, setFailure] = useState<string>();
  const [saving, setSaving] = useState(false);
  const inFlight = useRef<AbortController | null>(null);
  useEffect(() => () => inFlight.current?.abort(), []);
  const loader = useCallback(async (signal: AbortSignal) => {
    const rows = await client.getAccounts(signal);
    if (!Array.isArray(rows)) throw new Error('Accounts unavailable.');
    return rows.find((account) => sameAccount(account, identity)) ?? null;
  }, [client, identity]);
  const state = useLoadBoundary(JSON.stringify(identity), loader);
  const refresh = () => { if (!saving) void state.refresh(); };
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
    } catch {
      if (!controller.signal.aborted) setFailure('Could not save the account name. Check your connection and try again.');
    } finally {
      inFlight.current = null;
      if (!controller.signal.aborted) setSaving(false);
    }
  };
  const kind = account ? portfolioKindLabel(account.kind) : '';
  return <Screen backdrop="home" header={<ScreenHeader title={account?.name || 'Account details'}
    subtitle={account ? portfolioProviderLabel(account.provider) + ' · ' + kind : undefined} onBack={onBack} />}
    refreshControl={refreshControl}>
    <LoadBoundary state={state} loadingLabel="Loading account" failureTitle="Account unavailable" empty={!account}
      emptyTitle="Account not found" emptyMessage="This account is no longer available among your imported accounts." onRetry={refresh}>
      {account ? <View style={{ gap: spacing.md }}>
        <Panel>
          <Detail label="Account number" value={maskedPortfolioNumber(account.accountNumber)} />
          {account.accountType ? <Detail label="Account type" value={account.accountType} /> : null}
          {accountBalanceFields(account).map(({ label, value }) => <Detail key={label} label={label} value={zar.format(value)} />)}
          {account.statementToDate ? <Detail label="Latest statement" value={account.statementToDate.slice(0, 10)} /> : null}
          {kind === 'Credit' && Number.isFinite(account.creditLimit) ? <Detail label="Credit limit" value={zar.format(account.creditLimit!)} /> : null}
          {kind === 'Credit' && Number.isFinite(account.creditInterestRatePercent) ? <Detail label="Interest rate" value={account.creditInterestRatePercent + '%'} /> : null}
          {kind === 'Savings' && Number.isFinite(account.noticePeriodDays) ? <Detail label="Notice period" value={account.noticePeriodDays + ' days'} /> : null}
        </Panel>
        {isEligibleCreditAccount(account) ? <ActionButton label="Credit utilisation" variant="secondary" onPress={() => onCredit(account)} /> : null}
        <ActionButton label="Edit account" variant="secondary" onPress={() => setDraft(account.name)} />
      </View> : null}
    </LoadBoundary>
    {draft !== undefined && account ? <BottomSheet visible title="Edit account" onClose={close}
      footer={<ConfirmationActions confirmLabel={failure ? 'Try again' : 'Save name'} onCancel={close}
        onConfirm={() => { void rename(); }} busy={saving} confirmDisabled={!draft.trim() || draft.trim() === account.name} />}>
      <TextField label="Account name" value={draft} disabled={saving} onChangeText={(value) => { setDraft(value); setFailure(undefined); }} />
      <Detail label="Bank" value={portfolioProviderLabel(account.provider)} />
      <Detail label="Account number" value={maskedPortfolioNumber(account.accountNumber)} />
      {failure ? <Text accessibilityRole="alert" style={[typography.caption, { color: colors.muted }]}>{failure}</Text> : null}
    </BottomSheet> : null}
  </Screen>;
}

function Detail({ label, value }: { label: string; value: string }) {
  const { colors } = useAppTheme();
  return <View style={{ flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm }}>
    <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
    <Text style={[typography.compactLabel, { color: colors.text }]}>{value}</Text>
  </View>;
}
