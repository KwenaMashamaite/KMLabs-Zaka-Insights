import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { formatMoney } from '../../transactions/viewmodels/transactionFormatting';

import { savingsAccountLabel, savingsBalances } from '../viewmodels/savingsBalances';
import { useSavingsAccounts } from '../viewmodels/useSavingsAccounts';
import { SavingsBalancePanel } from './SavingsBalancePanel';

interface SavingsBalanceBreakdownViewProps {
  accountKey: string | null;
  accounts: ReturnType<typeof useSavingsAccounts>;
  onBack: () => void;
  onOpenUploads: () => void;
}

export function SavingsBalanceBreakdownView({ accountKey, accounts: accountState, onBack, onOpenUploads }: SavingsBalanceBreakdownViewProps) {
  const { colors } = useAppTheme();
  const { refresh, ...state } = accountState;
  const balances = savingsBalances(state.data ?? [], accountKey);
  const selected = balances.accounts[0]?.account;
  const scope = accountKey === null ? 'All savings accounts' : selected ? savingsAccountLabel(selected) : 'Selected account';
  const refreshControl = useLoadRefreshControl(state.activity, () => { void refresh(); });

  return (
    <Screen
      header={<ScreenHeader title="Balance breakdown" subtitle={scope} onBack={onBack} />}
      refreshControl={refreshControl}
    >
      <LoadBoundary
        state={state}
        loadingLabel="Loading savings breakdown"
        failureTitle="Couldn’t load savings"
        empty={state.data?.length === 0 && accountKey === null}
        emptyTitle="No savings accounts yet"
        emptyMessage="Import an eligible savings statement to see your balances."
        emptyActionLabel="Open Uploads"
        onEmptyAction={onOpenUploads}
        onRetry={() => { void refresh(); }}
        refreshingLabel="Refreshing savings…"
      >
        {!balances.selectionFound ? (
          <FeedbackNotice
            title="Account unavailable"
            message="This savings account is no longer available. Go back to choose another account."
            actionLabel="Go back"
            onAction={onBack}
          />
        ) : (
          <View style={styles.content}>
            <SavingsBalancePanel total={balances.total} count={balances.accounts.length} />
            <Text accessibilityRole="header" style={[styles.title, { color: colors.text }]}>By account</Text>
            {balances.accounts.map(({ account, key, share }) => (
              <Panel key={key} style={styles.row}>
                <View style={styles.rowHeading}>
                  <Text style={[styles.name, { color: colors.text }]}>{savingsAccountLabel(account)}</Text>
                  <Text style={[styles.amount, { color: colors.text }]}>{formatMoney(account.currentBalance)}</Text>
                </View>
                {share !== null ? (
                  <View
                    accessibilityLabel={Math.round(share * 100) + '% of selected savings'}
                    accessibilityRole="progressbar"
                    accessibilityValue={{ min: 0, max: 100, now: Math.round(share * 100) }}
                    style={[styles.track, { backgroundColor: colors.surfaceRaised }]}
                  >
                    <View style={[styles.fill, { backgroundColor: colors.positive, width: `${share * 100}%` as const }]} />
                  </View>
                ) : null}
              </Panel>
            ))}
            <Text style={[typography.caption, { color: colors.muted }]}>
              {balances.accounts.some((item) => item.share === null)
                ? 'Shares are unavailable when the selected balance is zero or includes negative amounts.'
                : 'Each bar shows the account’s share of the selected savings balance.'}
            </Text>
          </View>
        )}
      </LoadBoundary>
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.sm },
  title: { fontSize: 18, fontWeight: '900', marginTop: spacing.md },
  row: { gap: spacing.sm, padding: spacing.md },
  rowHeading: { alignItems: 'center', flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  name: { ...typography.body, flexGrow: 1, flexShrink: 1, fontWeight: '800' },
  amount: { ...typography.body, fontWeight: '800' },
  track: { borderRadius: radius.round, height: 6, overflow: 'hidden' },
  fill: { borderRadius: radius.round, height: '100%' },
});
