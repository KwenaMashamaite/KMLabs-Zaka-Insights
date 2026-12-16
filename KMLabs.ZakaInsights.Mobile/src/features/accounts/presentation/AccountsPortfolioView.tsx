import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import type { AccountIdentity } from '../models/AccountIdentity';
import { useCallback, useEffect, useState } from 'react';
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { ListActionRow } from '../../../shared/components/ListActionRow';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { SelectField } from '../../../shared/components/SelectField';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import { accountBalanceFields, filteredPortfolio, maskedPortfolioNumber, portfolioKindLabel, portfolioProviderLabel, sameAccount } from '../viewmodels/accountPortfolio';

interface AccountsPortfolioViewProps {
  client: Pick<ITransactionsApiClient, 'getAccounts'>;
  onCombinedCredit: () => void;
  removedAccount?: AccountIdentity;
  onDismissRemoval: () => void;
  onBack: () => void;
  onAccount: (account: AccountIdentity) => void;
}

interface PortfolioFilter {
  provider: string | null;
  kind: string | null;
}

const clear: PortfolioFilter = { provider: null, kind: null };
const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });

export function AccountsPortfolioView({ client, onBack, onAccount, onCombinedCredit, removedAccount, onDismissRemoval }: AccountsPortfolioViewProps) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const stackBalances = width / Math.max(fontScale, 1) < 375;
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
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  useEffect(() => {
    if (removedAccount) state.updateData((rows) => rows.filter((account) => !sameAccount(account, removedAccount)));
  }, [removedAccount, state.updateData]);
  const rows = state.data ?? [];
  const groups = filteredPortfolio(rows, filters.provider, filters.kind, search);
  const providers = [...new Map(rows.map(({ provider }) => [provider.toLowerCase(), provider])).values()]
    .sort((a, b) => portfolioProviderLabel(a).localeCompare(portfolioProviderLabel(b)));
  const types = [...new Set(rows.map(({ kind }) => portfolioKindLabel(kind)))].sort();
  const scope = [filters.provider && portfolioProviderLabel(filters.provider), filters.kind].filter(Boolean).join(' · ');
  const count = groups.reduce((sum, group) => sum + group.accounts.length, 0);
  const providerLabel = (value: string | null) => value ? portfolioProviderLabel(value) : 'All providers';

  return (
    <Screen backdrop="home" header={<ScreenHeader title="Accounts" description="Browse balances and credit across your imported accounts." onBack={onBack} />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        <ListActionRow>
          <ActionButton label="Filters" variant="secondary" disabled={!state.data} onPress={() => setDraft(filters)} />
          <ActionButton label="Combined credit utilisation" variant="secondary" onPress={onCombinedCredit} />
        </ListActionRow>
        {removedAccount ? <FeedbackNotice title="Imported account deleted" message="Its associated imported data was removed." tone="success"
          actionLabel="Dismiss" onAction={onDismissRemoval} /> : null}
        <SearchField placeholder="Search accounts" value={search} onChangeText={setSearch} />
        <Text style={[typography.caption, { color: colors.muted }]}>{scope ? scope + ' · ' : ''}{state.data ? count + (count === 1 ? ' account' : ' accounts') : ''}</Text>
        <LoadBoundary state={state} loadingLabel="Loading accounts" failureTitle="Accounts unavailable" empty={!groups.length}
          emptyTitle={rows.length ? 'No accounts match' : 'No imported accounts'}
          emptyMessage={rows.length ? 'Try a different search or clear the filters.' : 'Accounts will appear after their statements are imported.'}
          emptyActionLabel={rows.length ? 'Clear filters' : undefined} onEmptyAction={() => { setSearch(''); setFilters(clear); }} onRetry={refresh}>
          <View style={styles.stack}>
            {groups.map(({ label, accounts }) => <View key={label} style={styles.stack}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{label}</Text>
              {accounts.map((account) => {
                const balances = accountBalanceFields(account);
                return (
                  <Panel key={JSON.stringify([account.provider, account.accountNumber])} style={styles.row}
                    onPress={() => onAccount({ provider: account.provider, accountNumber: account.accountNumber })}>
                    <BankProviderIcon provider={account.provider} />
                    <View style={[styles.content, stackBalances && styles.contentStacked]}>
                      <View style={styles.copy}>
                        <Text numberOfLines={stackBalances ? undefined : 2}
                          style={[typography.contentHeading, { color: colors.text }]}>
                          {account.name || account.accountType || label}
                        </Text>
                        <Text style={[typography.caption, { color: colors.muted }]}>
                          {portfolioProviderLabel(account.provider)} · {maskedPortfolioNumber(account.accountNumber)}
                        </Text>
                        {account.accountType ? <Text style={[typography.caption, { color: colors.muted }]}>{account.accountType}</Text> : null}
                      </View>
                      <View style={[styles.balances, stackBalances && styles.balancesStacked]}>
                        {balances.length ? balances.map(({ label: field, value }) => (
                          <View key={field}>
                            <Text style={[typography.caption, { color: colors.muted }, !stackBalances && styles.alignEnd]}>{field}</Text>
                            <Text style={[typography.compactLabel, { color: colors.text }, !stackBalances && styles.alignEnd]}>
                              {money.format(value)}
                            </Text>
                          </View>
                        )) : <Text style={[typography.caption, { color: colors.muted }, !stackBalances && styles.alignEnd]}>Balance unavailable</Text>}
                      </View>
                    </View>
                    <ControlIcon name="chevron-right" size={16} color={colors.muted} />
                  </Panel>
                );
              })}
            </View>)}
          </View>
        </LoadBoundary>
      </View>
      {draft && !picker ? <BottomSheet visible title="Account filters" onClose={() => setDraft(undefined)}
        footer={<ConfirmationActions confirmLabel="Apply filters" onCancel={() => setDraft(undefined)}
          onConfirm={() => { setFilters(draft); setDraft(undefined); }} />}>
        <SelectField label="Provider" value={providerLabel(draft.provider)} onPress={() => setPicker('provider')} />
        <SelectField label="Account type" value={draft.kind ?? 'All account types'} onPress={() => setPicker('kind')} />
        <ActionButton label="Reset filters" variant="secondary" onPress={() => setDraft(clear)} />
      </BottomSheet> : null}
      {draft && picker ? <BottomSheet visible title={picker === 'provider' ? 'Choose a provider' : 'Choose an account type'} onClose={() => setPicker(undefined)}
        footer={<ActionButton label="Done" onPress={() => setPicker(undefined)} />}>
        {[null, ...(picker === 'provider' ? providers : types)].map((option) => <SelectablePanel key={option ?? 'all'}
          selected={draft[picker] === option} label={picker === 'provider' ? providerLabel(option) : option ?? 'All account types'}
          onPress={() => setDraft({ ...draft, [picker]: option })} />)}
      </BottomSheet> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  row: { minHeight: 56, flexDirection: 'row', alignItems: 'center', gap: spacing.sm, padding: spacing.sm },
  content: { minWidth: 0, flex: 1, flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  contentStacked: { flexDirection: 'column', alignItems: 'stretch', gap: spacing.sm },
  copy: { minWidth: 0, flexShrink: 1, flexGrow: 1, gap: spacing.xs },
  balances: { minWidth: 0, maxWidth: '48%', flexShrink: 1, gap: spacing.xs },
  balancesStacked: { maxWidth: '100%' },
  alignEnd: { textAlign: 'right' },
});
