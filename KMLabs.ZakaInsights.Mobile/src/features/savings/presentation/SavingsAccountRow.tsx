import { StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { formatMoney } from '../../transactions/viewmodels/transactionFormatting';
import type { SavingsAccount } from '../models/SavingsAccount';
import { savingsAccountDetail, savingsAccountLabel } from '../viewmodels/savingsBalances';

export function SavingsAccountRow({ account }: { account: SavingsAccount }) {
  const { colors } = useAppTheme();
  return (
    <Panel style={styles.row}>
      <View style={[styles.icon, { backgroundColor: colors.surfaceRaised }]}>
        <ControlIcon name="bank" color={colors.muted} size={18} />
      </View>
      <View style={styles.copy}>
        <Text style={[styles.title, { color: colors.text }]}>{savingsAccountLabel(account)}</Text>
        <Text style={[typography.caption, { color: colors.muted }]}>{savingsAccountDetail(account)}</Text>
      </View>
      <Text style={[styles.amount, { color: colors.text }]}>{formatMoney(account.currentBalance)}</Text>
    </Panel>
  );
}

const styles = StyleSheet.create({
  row: { alignItems: 'center', flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, padding: spacing.md },
  icon: { alignItems: 'center', borderRadius: radius.sm, height: 36, justifyContent: 'center', width: 36 },
  copy: { flexGrow: 1, flexShrink: 1, gap: spacing.xs, minWidth: 100 },
  title: { ...typography.body, fontWeight: '800' },
  amount: { ...typography.body, flexShrink: 1, fontWeight: '800' },
});
