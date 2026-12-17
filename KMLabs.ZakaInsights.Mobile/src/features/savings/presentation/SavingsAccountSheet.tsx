import { useEffect, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
import { spacing } from '../../../theme/layoutTokens';
import type { SavingsAccount } from '../models/SavingsAccount';
import { savingsAccountDetail, savingsAccountKey, savingsAccountLabel } from '../viewmodels/savingsBalances';

import { SavingsAccountOption } from './SavingsAccountControls';

interface SavingsAccountSheetProps {
  accounts: SavingsAccount[];
  selectedKey: string | null;
  visible: boolean;
  onClose: () => void;
  onSelect: (key: string | null) => void;
}

export function SavingsAccountSheet({ accounts, selectedKey, visible, onClose, onSelect }: SavingsAccountSheetProps) {
  const [pendingKey, setPendingKey] = useState<string | null>(selectedKey);

  useEffect(() => {
    if (visible) {
      setPendingKey(selectedKey);
    }
  }, [visible, selectedKey]);

  const valid = pendingKey === null || accounts.some((account) => savingsAccountKey(account) === pendingKey);

  function confirm() {
    if (valid) {
      onSelect(pendingKey);
      onClose();
    }
  }

  return (
    <BottomSheet
      visible={visible}
      title="Savings account"
      subtitle="Choose the account scope for this workspace"
      onClose={onClose}
      footer={<ConfirmationActions confirmLabel="Done" onCancel={onClose} onConfirm={confirm} confirmDisabled={!valid} />}
    >
      <View style={styles.options}>
        <SavingsAccountOption title="All savings accounts" detail="Show balances for every account"
          selected={pendingKey === null} onPress={() => setPendingKey(null)} />
        {accounts.map((account) => {
          const key = savingsAccountKey(account);
          return <SavingsAccountOption key={key} account={account} title={savingsAccountLabel(account)}
            detail={savingsAccountDetail(account)} selected={pendingKey === key} onPress={() => setPendingKey(key)} />;
        })}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  options: { gap: spacing.xs },
});
