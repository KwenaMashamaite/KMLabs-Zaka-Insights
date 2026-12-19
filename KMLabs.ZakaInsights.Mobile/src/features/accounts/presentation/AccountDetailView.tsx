import { errorMessageOf } from '../../../shared/errors/errors';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { toAppError } from '../../../shared/errors/errors';
import type { AppError } from '../../../shared/errors/AppError';
import { usePreventRemove } from '@react-navigation/native';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useCallback, useEffect, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { ControlIcon } from '../../../shared/components/ControlIcon';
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
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import type { TransactionAccount } from '../../transactions/models/TransactionAccount';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import type { AccountIdentity } from '../models/AccountIdentity';
import type { AccountDetailsClient } from '../services/AccountDetailsClient';
import { maskedPortfolioNumber, portfolioProviderLabel, sameAccount } from '../viewmodels/accountPortfolio';
import { isEligibleCreditAccount } from '../viewmodels/creditUtilization';
import { latestCreditSnapshot, type CreditAccountIdentity } from '../viewmodels/creditUtilization';
import { creditDateLabel } from '../viewmodels/creditPeriods';
import { accountStatementHistory } from '../viewmodels/accountStatementHistory';
import type { CreditUtilizationClient } from '../services/CreditUtilizationClient';
import { formatMonth } from '../../transactions/viewmodels/transactionFormatting';
import { AccountBrandRow } from './AccountBrandRow';
import { AccountDetailCard } from './AccountDetailCard';

const percent = new Intl.NumberFormat('en-ZA', { style: 'percent', maximumFractionDigits: 1 });

export function AccountDetailView({ identity, client, writer, creditClient, onBack, onCredit, onRemoved, onStatements }: {
  identity: AccountIdentity; client: Pick<ITransactionsApiClient, 'getAccounts'>; writer: AccountDetailsClient; creditClient: Pick<CreditUtilizationClient, 'get'>;
  onStatements: (identity: AccountIdentity) => void;
  onRemoved: (identity: AccountIdentity) => void;
  onBack: () => void; onCredit: (account: CreditAccountIdentity & { name?: string }) => void;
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
  const account = state.data;
  const creditKind = account && isEligibleCreditAccount(account) ? account.kind : undefined;
  const loadCredit = useCallback(async (signal: AbortSignal) => {
    if (creditKind === undefined) return null;
    return latestCreditSnapshot(await creditClient.get({ ...identity, kind: creditKind }, signal)) ?? null;
  }, [creditClient, identity, creditKind]);
  const credit = useLoadBoundary('account-detail-credit:' + JSON.stringify(identity), loadCredit, creditKind !== undefined);
  const snapshot = credit.data;
  const refresh = () => {
    if (saving || removing) return;
    void state.refresh();
    if (creditKind !== undefined) void credit.refresh();
  };
  const refreshControl = useLoadRefreshControl(credit.activity === 'refresh' ? 'refresh' : state.activity, refresh);
  const close = () => { if (!inFlight.current) { setDraft(undefined); setFailure(undefined); } };
  const rename = async () => {
    if (!account || !draft?.trim() || draft.trim() === account.name || inFlight.current) return;
    const controller = new AbortController();
    inFlight.current = controller;
    setSaving(true);
    setFailure(undefined);
    try {
      const saved = await writer.rename(account, draft.trim(), controller.signal);
      if (!controller.signal.aborted) { state.updateData(() => saved); setDraft(undefined); }
    } catch (error) {
      if (!controller.signal.aborted) setFailure(errorMessageOf(error, 'Couldn’t save the account name.'));
    } finally {
      inFlight.current = null;
      if (!controller.signal.aborted) setSaving(false);
    }
  };
  usePreventRemove(removing || saving, () => {});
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

  const latestMonth = account ? accountStatementHistory(account)[0]?.month : undefined;
  const latestDate = account?.statementToDate ? creditDateLabel(account.statementToDate) : undefined;
  const statementCaption = latestDate && latestDate !== 'Date unavailable' ? latestDate : latestMonth && formatMonth(latestMonth);
  return <Screen backdrop="home" header={<ScreenHeader title="Account details"
    description="View your balance and manage this account." onBack={removing || saving ? undefined : onBack} />}
    refreshControl={removing || saving ? undefined : refreshControl}>
    <LoadBoundary state={state} loadingLabel="Loading account" failureTitle="Account unavailable" empty={!account}
      emptyTitle="Account not found" emptyMessage="This account is no longer available among your imported accounts." onRetry={refresh}>
      {account ? <View style={styles.stack}>
        <AccountDetailCard account={account} disabled={removing || saving} onEdit={() => setDraft(account.name)} />
        {creditKind !== undefined ? <Panel style={styles.card}
          onPress={() => onCredit({ ...identity, kind: creditKind, name: account.name })}>
          <View style={styles.row}>
            <AppArtwork name="chart" size={27} />
            <View style={styles.copy}>
              <Text style={[typography.contentHeading, { color: colors.text }]}>Credit utilisation</Text>
              <Text style={[typography.caption, { color: colors.muted }]}>
                {snapshot ? creditDateLabel(snapshot.date) : credit.activity === 'initial' ? 'Loading utilisation' : 'No current utilisation available'}
              </Text>
            </View>
            {snapshot ? <Text style={[typography.contentHeading, { color: colors.informationText }]}>
              {percent.format(snapshot.percent / 100)}
            </Text> : null}
            <ControlIcon name="chevron-right" size={16} color={colors.muted} />
          </View>
          {snapshot ? <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
            style={[styles.track, { backgroundColor: colors.offset }]}>
            <View style={[styles.fill, { backgroundColor: colors.informationText, width: `${snapshot.progress}%` }]} />
          </View> : null}
        </Panel> : null}
        <Panel style={[styles.card, styles.row]} onPress={() => onStatements(identity)}>
          <AppArtwork name="receipt" size={27} />
          <View style={styles.copy}>
            <Text style={[typography.contentHeading, { color: colors.text }]}>Statement history</Text>
            <Text style={[typography.caption, { color: colors.muted }]}>
              {statementCaption ? 'Latest statement · ' + statementCaption : 'Open transactions and saved PDFs'}
            </Text>
          </View>
          <ControlIcon name="chevron-right" size={16} color={colors.muted} />
        </Panel>
        <ActionButton label="Delete imported account" icon="trash" variant="danger" disabled={saving || removing || removed || state.activity !== 'idle' || !!state.failure}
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
      <AccountBrandRow identity={account} />
      <TextField label="Account name" value={draft} disabled={saving} onChangeText={(value) => { setDraft(value); setFailure(undefined); }} />
      {failure ? <FeedbackNotice title={failure} compact /> : null}
    </BottomSheet> : null}
  </Screen>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  card: { padding: spacing.md, gap: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  track: { height: 6, borderRadius: radius.sm, overflow: 'hidden' },
  fill: { height: '100%', borderRadius: radius.sm },
});
