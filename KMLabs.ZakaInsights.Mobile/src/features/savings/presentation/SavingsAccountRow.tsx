import { StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { formatMoney } from '../../transactions/viewmodels/transactionFormatting';
import type { SavingsAccount } from '../models/SavingsAccount';
import { savingsAccountDetail, savingsAccountLabel } from '../viewmodels/savingsBalances';

export function SavingsAccountRow({ account }: { account: SavingsAccount }) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const largeText = width / fontScale < 275;
  return (
    <Panel style={[styles.row, largeText && styles.stacked]}>
      <View style={[styles.icon, { backgroundColor: colors.surfaceRaised }]}>
        <ControlIcon name="bank" color={colors.muted} size={18} />
      </View>
      <View style={styles.copy}>
        <Text style={[styles.title, { color: colors.text }]}>{savingsAccountLabel(account)}</Text>
        <Text style={[typography.caption, { color: colors.muted }]}>{savingsAccountDetail(account)}</Text>
      </View>
      <Text style={[styles.amount, largeText && styles.stackedAmount, { color: colors.text }]}>{formatMoney(account.currentBalance)}</Text>
    </Panel>
  );
}

const styles = StyleSheet.create({
  row: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm, padding: spacing.md },
  icon: { alignItems: 'center', borderRadius: radius.sm, height: 36, justifyContent: 'center', width: 36 },
  copy: { flex: 1, gap: spacing.xs, minWidth: 0 },
  title: { ...typography.contentHeading },
  amount: { ...typography.contentHeading, flexShrink: 1, maxWidth: '47%', textAlign: 'right', fontVariant: ['tabular-nums'] },
  stacked: { flexWrap: 'wrap' },
  stackedAmount: { flexBasis: '100%', maxWidth: '100%' },
});
