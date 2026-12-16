import { useEffect, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';

import { savingsAccountKey, savingsAccountLabel, savingsBalances } from '../viewmodels/savingsBalances';
import { useSavingsAccounts } from '../viewmodels/useSavingsAccounts';
import { SelectField } from '../../../shared/components/SelectField';
import { SavingsAccountRow } from './SavingsAccountRow';
import { SavingsAccountSheet } from './SavingsAccountSheet';
import { SavingsBalancePanel } from './SavingsBalancePanel';

interface SavingsViewProps {
  accounts: ReturnType<typeof useSavingsAccounts>;
  onBack: () => void;
  onOpenUploads: () => void;
  onContributions: (accountKey: string | null) => void;
  onGoals: (accountKey: string | null) => void;
  onBreakdown: (accountKey: string | null) => void;
}

export function SavingsView({ accounts: accountState, onBack, onOpenUploads, onBreakdown, onGoals, onContributions }: SavingsViewProps) {
  const { colors } = useAppTheme();
  const { refresh, ...state } = accountState;
  const [selectedKey, setSelectedKey] = useState<string | null>(null);
  const [sheetOpen, setSheetOpen] = useState(false);
  const accounts = state.data ?? [];
  const selected = accounts.find((account) => savingsAccountKey(account) === selectedKey);
  const effectiveKey = selected ? selectedKey : null;
  const balances = savingsBalances(accounts, effectiveKey);
  const refreshControl = useLoadRefreshControl(state.activity, () => { void refresh(); });

  useEffect(() => {
    if (state.data !== undefined && selectedKey !== null &&
      !state.data.some((account) => savingsAccountKey(account) === selectedKey)) {
      setSelectedKey(null);
    }
    if (state.data !== undefined && state.data.length === 0) {
      setSheetOpen(false);
    }
  }, [state.data, selectedKey]);

  return (
    <Screen
      backdrop="home"
      edges={['top', 'right', 'left']}
      header={<ScreenHeader showBrand title="Savings" description="Review your balances, contributions and progress towards goals." onBack={onBack} />}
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
        refreshingLabel="Refreshing savings…"
      >
        <View style={styles.content}>
          <SelectField
            label="Account"
            value={selected ? savingsAccountLabel(selected) + ' · ' + selected.accountNumber.slice(-4) : 'All savings accounts'}
            expanded={sheetOpen}
            onPress={() => setSheetOpen(true)}
          />
          <SavingsBalancePanel total={balances.total} count={balances.accounts.length} illustration />
          <Text accessibilityRole="header" style={[styles.title, { color: colors.text }]}>Savings accounts</Text>
          <View style={styles.list}>
            {balances.accounts.map(({ account, key }) => <SavingsAccountRow key={key} account={account} />)}
          </View>
          <ActionButton label="Contributions" icon="history" variant="secondary" onPress={() => onContributions(effectiveKey)} />
          <ActionButton label="Savings goals" icon="budgets" variant="secondary" onPress={() => onGoals(effectiveKey)} />
          <ActionButton label="Balance breakdown" icon="chart" variant="secondary" onPress={() => onBreakdown(effectiveKey)} />
        </View>
      </LoadBoundary>
      <SavingsAccountSheet
        accounts={accounts}
        selectedKey={selectedKey}
        visible={sheetOpen}
        onClose={() => setSheetOpen(false)}
        onSelect={setSelectedKey}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.md },
  title: { ...typography.contentHeading },
  list: { gap: spacing.sm },
});
