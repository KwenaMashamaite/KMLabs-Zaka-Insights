import { Ref } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { formatMoney } from '../../viewmodels/transactionFormatting';
import { transferMatchPresentation } from '../../viewmodels/transferMatchPresentation';
import { ledgerAccountSuffix, ledgerAmount, ledgerDateLabel, transactionAmountColor } from '../../viewmodels/transactionLedgerPresentation';

interface LedgerTransactionRowProps {
  transaction: TransactionRecord;
  onPress: () => void;
  rowRef?: Ref<View>;
  showBalance?: boolean;
  showDate?: boolean;
}

export function LedgerTransactionRow({ transaction, onPress, rowRef, showBalance = false, showDate = false }: LedgerTransactionRowProps) {
  const { colors, themeMode } = useAppTheme();
  const { amount, direction } = ledgerAmount(transaction);
  const description = transaction.nameOverride || transaction.descriptionOverride || transaction.description;
  const category = transaction.categoryOverride || transaction.category || 'Uncategorised';
  const metadata = [category, transaction.provider, ledgerAccountSuffix(transaction.accountNumber)].filter(Boolean).join(' · ');
  const sign = amount ? direction === 'in' ? '+' : direction === 'out' ? '−' : '' : '';
  const match = transferMatchPresentation(transaction, themeMode);
  const flags = [
    transaction.isSplitParent ? 'Split' : transaction.parentTransactionId != null ? 'Split item' : '',
    match?.label,
  ].filter(Boolean);

  return (
    <Panel style={[styles.panel, match?.style]}>
      <Pressable ref={rowRef} accessibilityRole="button" onPress={onPress} style={({ pressed }) => [styles.main, pressed && styles.pressed]}>
        <View style={[styles.icon, { backgroundColor: colors.surfaceRaised }]}>
          <ControlIcon name="receipt" color={colors.muted} />
        </View>
        <View style={styles.copy}>
          <View style={styles.titleRow}>
            <Text style={[styles.title, { color: colors.text }]}>{description}</Text>
            <Text style={[styles.amount, { color: transactionAmountColor(direction, colors) }]}>{sign}{formatMoney(amount)}</Text>
          </View>
          {transaction.nameOverride && transaction.nameOverride !== (transaction.descriptionOverride || transaction.description) ? (
            <Text style={[typography.caption, { color: colors.muted }]}>
              Description · {transaction.descriptionOverride || transaction.description}
            </Text>
          ) : null}
          <Text style={[typography.caption, { color: colors.muted }]}>{metadata}</Text>
          {showDate ? <Text style={[typography.caption, { color: colors.muted }]}>{ledgerDateLabel(transaction.date.slice(0, 10))}</Text> : null}
          {showBalance && transaction.balance != null ? (
            <Text style={[typography.caption, { color: colors.muted }]}>Balance · {formatMoney(transaction.balance)}</Text>
          ) : null}
          {flags.length ? (
            <View style={styles.flags}>
              {flags.map((flag) => <Text key={flag} style={[styles.flag, { color: colors.muted, backgroundColor: colors.surfaceRaised }]}>{flag}</Text>)}
            </View>
          ) : null}
        </View>
      </Pressable>
    </Panel>
  );
}

const styles = StyleSheet.create({
  panel: { padding: spacing.md },
  main: { flexDirection: 'row', gap: spacing.md, alignItems: 'flex-start' },
  pressed: { opacity: 0.75 },
  icon: { alignItems: 'center', justifyContent: 'center', width: 38, height: 38, borderRadius: radius.md },
  copy: { flex: 1, gap: spacing.xs },
  titleRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', columnGap: spacing.sm },
  title: { ...typography.contentHeading, flexGrow: 1, flexShrink: 1 },
  amount: { ...typography.contentHeading, fontVariant: ['tabular-nums'] },
  flags: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.xs },
  flag: { ...typography.compactLabel, borderRadius: radius.sm, paddingHorizontal: spacing.sm, paddingVertical: 2 },
});
