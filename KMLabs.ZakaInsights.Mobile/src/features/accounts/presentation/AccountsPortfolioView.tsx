import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import type { AccountIdentity } from '../models/AccountIdentity';
import { useCallback, useEffect, useState } from 'react';
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { AppArtwork, type AppArtworkName } from '../../../shared/components/AppArtwork';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { FilterChoiceSheet } from '../../../shared/components/FilterChoiceSheet';
import { FilterPage } from '../../../shared/components/FilterPage';
import { SheetConfirmationAction } from '../../../shared/components/ConfirmationActions';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { SelectField } from '../../../shared/components/SelectField';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import { filteredPortfolio, maskedPortfolioNumber, portfolioKindLabel, portfolioProviderLabel, sameAccount } from '../viewmodels/accountPortfolio';
import { isEligibleCreditAccount, latestCombinedCreditSnapshot, type CreditAccountIdentity } from '../viewmodels/creditUtilization';
import type { CreditUtilizationClient } from '../services/CreditUtilizationClient';
import { AccountsCreditSummaryCard } from './AccountsCreditSummaryCard';


interface AccountsPortfolioViewProps {
  client: Pick<ITransactionsApiClient, 'getAccounts'>;
  creditClient: Pick<CreditUtilizationClient, 'getCombined'>;
  onCombinedCredit: () => void;
  removedAccount?: AccountIdentity;
  onDismissRemoval: () => void;
  onBack?: () => void;
  onAccount: (account: AccountIdentity) => void;
}

interface PortfolioFilter {
  provider: string | null;
  kind: string | null;
}

const clear: PortfolioFilter = { provider: null, kind: null };
const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });

const artwork: Record<string, AppArtworkName> = { Transactional: 'wallet', Savings: 'savings', Credit: 'creditCard' };

export function AccountsPortfolioView({ client, creditClient, onBack, onAccount, onCombinedCredit, removedAccount, onDismissRemoval }: AccountsPortfolioViewProps) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const effectiveWidth = width / Math.max(fontScale, 1);
  const stackToolbar = effectiveWidth < 315;
  const stackBalances = effectiveWidth < 300;
  const [search, setSearch] = useState('');
  const [filters, setFilters] = useState(clear);
  const [draft, setDraft] = useState<PortfolioFilter>();
  const [picker, setPicker] = useState<keyof PortfolioFilter>();
  const load = useCallback(async (signal: AbortSignal) => {
    const rows = await client.getAccounts(signal);
    if (!Array.isArray(rows) || rows.some((row) => !row || typeof row.name !== 'string' || typeof row.provider !== 'string'
      || typeof row.accountNumber !== 'string')) throw new Error('The account list was not returned.');
    return rows;
  }, [client]);
  const state = useLoadBoundary('accounts-portfolio', load);
  useEffect(() => {
    if (removedAccount) state.updateData((rows) => rows.filter((account) => !sameAccount(account, removedAccount)));
  }, [removedAccount, state.updateData]);
  const rows = state.data ?? [];
  const eligibleKey = JSON.stringify(rows.filter(isEligibleCreditAccount)
    .map(({ provider, accountNumber, kind }) => ({ provider, accountNumber, kind }))
    .sort((left, right) => left.provider.localeCompare(right.provider) || left.accountNumber.localeCompare(right.accountNumber)));
  const hasCreditAccounts = eligibleKey !== '[]';
  const loadCredit = useCallback(async (signal: AbortSignal) => {
    const accounts: CreditAccountIdentity[] = JSON.parse(eligibleKey);
    return latestCombinedCreditSnapshot(await creditClient.getCombined(accounts, signal)) ?? null;
  }, [creditClient, eligibleKey]);
  const credit = useLoadBoundary('accounts-credit:' + eligibleKey, loadCredit, hasCreditAccounts);
  const refresh = () => {
    void state.refresh();
    if (hasCreditAccounts) void credit.refresh();
  };
  const refreshControl = useLoadRefreshControl(state.activity === 'refresh' || credit.activity === 'refresh'
    ? 'refresh' : state.activity, refresh);

  const groups = filteredPortfolio(rows, filters.provider, filters.kind, search);
  const providers = [...new Map(rows.map(({ provider }) => [provider.toLowerCase(), provider])).values()]
    .sort((a, b) => portfolioProviderLabel(a).localeCompare(portfolioProviderLabel(b)));
  const types = [...new Set(rows.map(({ kind }) => portfolioKindLabel(kind)))].sort();
  const scope = [filters.provider && portfolioProviderLabel(filters.provider), filters.kind].filter(Boolean).join(' · ');
  const count = groups.reduce((sum, group) => sum + group.accounts.length, 0);
  const providerLabel = (value: string | null) => value ? portfolioProviderLabel(value) : 'All providers';

  if (draft) {
    return (
      <FilterPage title="Account filters" onBack={() => setDraft(undefined)}
        footer={<SheetConfirmationAction confirmLabel="Apply filters"
          onConfirm={() => { setFilters(draft); setDraft(undefined); }} />}>
        <View style={styles.stack}>
          <SelectField label="Provider" value={providerLabel(draft.provider)} expanded={picker === 'provider'}
            onPress={() => setPicker('provider')} />
          <SelectField label="Account type" value={draft.kind ?? 'All account types'} expanded={picker === 'kind'}
            onPress={() => setPicker('kind')} />
          <ActionButton label="Reset filters" variant="secondary" onPress={() => setDraft(clear)} />
        </View>
        {picker ? <FilterChoiceSheet title={picker === 'provider' ? 'Choose a provider' : 'Choose an account type'}
          value={draft[picker]}
          options={[null, ...(picker === 'provider' ? providers : types)].map((value) => ({
            value, label: picker === 'provider' ? providerLabel(value) : value ?? 'All account types',
          }))}
          onChange={(value) => setDraft({ ...draft, [picker]: value })} onClose={() => setPicker(undefined)} /> : null}
      </FilterPage>
    );
  }

  return (
    <Screen backdrop="home" header={<ScreenHeader title="Accounts" description={state.data ? 'Review balances and credit across ' + rows.length + (rows.length === 1 ? ' account.' : ' accounts.')
        : 'Review balances and credit across your accounts.'} onBack={onBack} />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        <AccountsCreditSummaryCard snapshot={hasCreditAccounts ? credit.data ?? undefined : undefined}
          loading={!state.data && !state.failure || hasCreditAccounts && credit.data === undefined && !credit.failure} onOpen={onCombinedCredit} />
        {removedAccount ? <FeedbackNotice title="Imported account deleted" message="Its associated imported data was removed." tone="success"
          actionLabel="Dismiss" onAction={onDismissRemoval} /> : null}
        <View style={[styles.toolbar, stackToolbar && styles.toolbarStacked]}>
          <View style={!stackToolbar && styles.search}>
            <SearchField accessibilityLabel="Search accounts" placeholder="Search accounts" value={search} onChangeText={setSearch} />
          </View>
          <ActionButton icon="filter" label="Filters" variant="secondary" disabled={!state.data} onPress={() => setDraft(filters)} />
        </View>
        {scope || search.trim() ? <Text style={[typography.caption, { color: colors.muted }]}>
          {scope ? scope + ' · ' : ''}{count + (count === 1 ? ' account' : ' accounts')}
        </Text> : null}
        <LoadBoundary state={state} loadingLabel="Loading accounts" failureTitle="Accounts unavailable" empty={!groups.length}
          emptyTitle={rows.length ? 'No accounts match' : 'No imported accounts'}
          emptyMessage={rows.length ? 'Try a different search or clear the filters.' : 'Accounts will appear after their statements are imported.'}
          emptyActionLabel={rows.length ? 'Clear filters' : undefined} onEmptyAction={() => { setSearch(''); setFilters(clear); }} onRetry={refresh}>
          <View style={styles.stack}>
            {groups.map(({ label, accounts }) => <View key={label} style={styles.stack}>
              <View style={styles.heading}>
                <AppArtwork name={artwork[label] ?? 'accounts'} size={24} />
                <Text accessibilityRole="header" style={[typography.contentHeading, styles.copy, { color: colors.text }]}>{label}</Text>
              </View>
              {accounts.map((account) => {
                const balance = account.currentBalance;
                const hasBalance = typeof balance === 'number' && Number.isFinite(balance);
                return (
                  <Panel key={JSON.stringify([account.provider, account.accountNumber])} style={styles.account}
                    onPress={() => onAccount({ provider: account.provider, accountNumber: account.accountNumber })}>
                    <View style={styles.identity}>
                      <BankProviderIcon provider={account.provider} />
                      <View style={styles.copy}>
                        <Text numberOfLines={stackBalances ? undefined : 2} style={[typography.contentHeading, { color: colors.text }]}>
                          {account.name || account.accountType || label}
                        </Text>
                        <Text style={[typography.caption, { color: colors.muted }]}>
                          {portfolioProviderLabel(account.provider)} · {maskedPortfolioNumber(account.accountNumber)}
                        </Text>
                      </View>
                      <ControlIcon name="chevron-right" size={16} color={colors.muted} />
                    </View>
                    <View style={[styles.balance, { borderTopColor: colors.softBorder }, stackBalances && styles.balanceStacked]}>
                      <Text style={[typography.caption, styles.balanceLabel, { color: colors.muted }]}>Current balance</Text>
                      <Text style={[hasBalance ? typography.contentHeading : typography.caption, styles.amount,
                        { color: !hasBalance ? colors.muted : balance < 0 ? colors.error : colors.text }]}>
                        {hasBalance ? money.format(balance) : 'Unavailable'}
                      </Text>
                    </View>
                  </Panel>
                );
              })}
            </View>)}
          </View>
        </LoadBoundary>
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  toolbar: { flexDirection: 'row', alignItems: 'stretch', gap: spacing.sm },
  toolbarStacked: { flexDirection: 'column' },
  search: { flex: 1, minWidth: 0 },
  heading: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  account: { gap: spacing.sm, padding: spacing.md },
  identity: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  balance: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm,
    flexDirection: 'row', alignItems: 'baseline', justifyContent: 'space-between', gap: spacing.sm },
  balanceStacked: { flexDirection: 'column', alignItems: 'stretch', gap: spacing.xs },
  balanceLabel: { flexShrink: 1 },
  amount: { flexShrink: 1, textAlign: 'right', fontVariant: ['tabular-nums'] },
});
