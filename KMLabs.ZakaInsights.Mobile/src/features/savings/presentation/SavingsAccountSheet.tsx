import { useEffect, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { SavingsAccount } from '../models/SavingsAccount';
import { savingsAccountDetail, savingsAccountKey, savingsAccountLabel } from '../viewmodels/savingsBalances';

interface SavingsAccountSheetProps {
  accounts: SavingsAccount[];
  selectedKey: string | null;
  visible: boolean;
  onClose: () => void;
  onSelect: (key: string | null) => void;
}

export function SavingsAccountSheet({ accounts, selectedKey, visible, onClose, onSelect }: SavingsAccountSheetProps) {
  const { colors } = useAppTheme();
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

  function option(key: string | null, title: string, detail: string) {
    const selected = pendingKey === key;
    return (
      <Pressable
        key={key ?? 'all'}
        accessibilityLabel={title + ', ' + detail}
        accessibilityRole="radio"
        accessibilityState={{ checked: selected }}
        onPress={() => setPendingKey(key)}
        style={({ pressed }) => pressed && styles.pressed}
      >
        <Panel variant={selected ? 'selected' : 'default'} style={styles.option}>
          <View style={styles.copy}>
            <Text style={[styles.title, { color: colors.text }]}>{title}</Text>
            <Text style={[typography.caption, { color: colors.muted }]}>{detail}</Text>
          </View>
          {selected ? <ControlIcon name="check" color={colors.positive} /> : null}
        </Panel>
      </Pressable>
    );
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
        {option(null, 'All savings accounts', 'Show balances for every account')}
        {accounts.map((account) => option(savingsAccountKey(account), savingsAccountLabel(account), savingsAccountDetail(account)))}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  options: { gap: spacing.xs },
  option: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm, minHeight: 52, padding: spacing.md },
  copy: { flex: 1, gap: spacing.xs, minWidth: 0 },
  title: { ...typography.body, fontWeight: '800' },
  pressed: { opacity: 0.78 },
});
