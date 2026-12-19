import { useCallback, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import type { CreditUtilizationClient } from '../services/CreditUtilizationClient';
import { portfolioProviderLabel } from '../viewmodels/accountPortfolio';
import { creditMonthlyPoints, creditPreset, creditRangeLabel } from '../viewmodels/creditPeriods';
import { isEligibleCreditAccount } from '../viewmodels/creditUtilization';
import { CombinedCreditFiltersView, combinedCreditRange, defaultCombinedCreditFilters } from './CombinedCreditFiltersView';
import { CombinedCreditHistory } from './CombinedCreditHistory';

export function CombinedCreditView({ client, accounts, onBack }: {
  client: CreditUtilizationClient; accounts: Pick<ITransactionsApiClient, 'getAccounts'>; onBack: () => void;
}) {
  const { colors } = useAppTheme();
  const [filters, setFilters] = useState(defaultCombinedCreditFilters);
  const [showFilters, setShowFilters] = useState(false);
  const { provider } = filters;
  const load = useCallback(async (signal: AbortSignal) => {
    const eligible = (await accounts.getAccounts(signal)).filter(isEligibleCreditAccount);
    const providers = [...new Set(eligible.map((account) => account.provider.toLowerCase()))].sort();
    const selected = eligible.filter((account) => !provider || account.provider.toLowerCase() === provider);
    return { providers, count: selected.length, data: selected.length ? await client.getCombined(selected, signal) : undefined };
  }, [accounts, client, provider]);
  const state = useLoadBoundary('combined-credit:' + (provider ?? 'all'), load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const dates = combinedCreditRange(filters);
  const earliest = state.data?.data?.points.reduce((start, point) => {
    const day = point.date.slice(0, 10);
    return /^\d{4}-\d{2}-\d{2}$/.test(day) && day < start ? day : start;
  }, creditPreset(12).from) ?? creditPreset(12).from;
  const monthly = state.data?.data ? creditMonthlyPoints(state.data.data, dates) : undefined;

  if (showFilters) {
    return <CombinedCreditFiltersView applied={filters} providers={state.data?.providers ?? []} earliest={earliest}
      onBack={() => setShowFilters(false)} onApply={(next) => { setFilters(next); setShowFilters(false); }} />;
  }

  return (
    <Screen header={<ScreenHeader eyebrow="Accounts" title="Credit utilisation"
      description="Track how much of your credit limit you use." onBack={onBack} />} refreshControl={refreshControl}>
      <View style={styles.stack}>
        <View style={styles.filterRow}>
          <View style={styles.filterCopy}>
            <Text style={[typography.contentHeading, { color: colors.text }]}>
              {creditRangeLabel(dates, filters.period === 'custom')}
            </Text>
            <Text style={[typography.body, { color: colors.muted }]}>
              {provider ? portfolioProviderLabel(provider) : 'All providers'}
            </Text>
          </View>
          <ActionButton icon="filter" label="Filters" variant="secondary" onPress={() => setShowFilters(true)} />
        </View>
        <LoadBoundary state={state} loadingLabel="Loading combined utilisation" failureTitle="Couldn’t load combined utilisation"
          empty={state.data?.count === 0 || monthly?.points.length === 0}
          emptyTitle={state.data?.count === 0 ? 'No eligible credit accounts' : 'No utilisation history in this period'}
          emptyMessage={state.data?.count === 0 ? 'Credit accounts appear after eligible statements are imported.'
            : 'Choose a different period or provider.'} onRetry={refresh}>
          {monthly?.points.length ? <CombinedCreditHistory value={monthly} /> : null}
        </LoadBoundary>
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  filterRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  filterCopy: { flexGrow: 1, flexShrink: 1, flexBasis: 140, gap: spacing.xs },
});
