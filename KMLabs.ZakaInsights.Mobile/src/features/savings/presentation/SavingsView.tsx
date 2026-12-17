import { useEffect, useState, type ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';

import { savingsAccountKey, savingsAccountLabel, savingsBalances } from '../viewmodels/savingsBalances';
import { useSavingsAccounts } from '../viewmodels/useSavingsAccounts';
import { SavingsAccountTrigger } from './SavingsAccountControls';
import { SavingsAccountRow } from './SavingsAccountRow';
import { SavingsAccountSheet } from './SavingsAccountSheet';
import { SavingsBalancePanel } from './SavingsBalancePanel';

interface SavingsViewProps {
  accounts: ReturnType<typeof useSavingsAccounts>;
  onBack?: () => void;
  onOpenUploads: () => void;
  selectedKey: string | null;
  onSelect: (accountKey: string | null) => void;
  workspaceTabs: ReactNode;
}

export function SavingsView({ accounts: accountState, onBack, onOpenUploads, selectedKey, onSelect, workspaceTabs }: SavingsViewProps) {
  const { colors } = useAppTheme();
  const { refresh, ...state } = accountState;
  const [sheetOpen, setSheetOpen] = useState(false);
  const accounts = state.data ?? [];
  const selected = accounts.find((account) => savingsAccountKey(account) === selectedKey);
  const effectiveKey = selected ? selectedKey : null;
  const balances = savingsBalances(accounts, effectiveKey);
  const refreshControl = useLoadRefreshControl(state.activity, () => { void refresh(); });

  useEffect(() => {
    if (state.data?.length === 0) {
      setSheetOpen(false);
    }
  }, [state.data]);

  return (
    <Screen
      backdrop="home"
      edges={['top', 'right', 'left']}
      header={<ScreenHeader title="Savings" description="Review your balances, contributions and progress towards goals." onBack={onBack} />}
      refreshControl={refreshControl}
    >
      <LoadBoundary
        state={state}
        loadingLabel="Loading savings"
        failureTitle="Couldn’t load savings"
        empty={accounts.length === 0}
        emptyTitle="No savings accounts yet"
        emptyMessage="Import an eligible savings statement to see your balances."
        emptyActionLabel="Open Uploads"
        onEmptyAction={onOpenUploads}
        onRetry={() => { void refresh(); }}
      >
        <SavingsBalancePanel total={balances.total} count={balances.accounts.length} illustration
          accountSelector={<SavingsAccountTrigger compact account={selected}
            value={selected ? savingsAccountLabel(selected) + ' · •••• ' + selected.accountNumber.slice(-4) : 'All savings accounts'}
            expanded={sheetOpen} onPress={() => setSheetOpen(true)} />} />
      </LoadBoundary>
      {workspaceTabs}
      {balances.accounts.length > 0 ? (
        <View style={styles.content}>
          <Text accessibilityRole="header" style={[styles.title, { color: colors.text }]}>Savings accounts</Text>
          <View style={styles.list}>
            {balances.accounts.map(({ account, key }) => <SavingsAccountRow key={key} account={account} />)}
          </View>
        </View>
      ) : null}
      <SavingsAccountSheet
        accounts={accounts}
        selectedKey={selectedKey}
        visible={sheetOpen}
        onClose={() => setSheetOpen(false)}
        onSelect={onSelect}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.md },
  title: { ...typography.contentHeading },
  list: { gap: spacing.sm },
});
