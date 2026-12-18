import type { Ref } from 'react';
import { Pressable, StyleSheet, Text, View, type StyleProp, type ViewStyle } from 'react-native';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { formatMoney } from '../../viewmodels/transactionFormatting';
import { transferMatchPresentation } from '../../viewmodels/transferMatchPresentation';
import { ledgerAccountSuffix, ledgerAmount, ledgerDateLabel, transactionAmountColor } from '../../viewmodels/transactionLedgerPresentation';

interface LedgerTransactionRowProps {
  transaction: TransactionRecord;
  onPress?: () => void;
  rowRef?: Ref<View>;
  showBalance?: boolean;
  showDate?: boolean;
}

export function LedgerTransactionRow({ transaction, onPress, rowRef, showBalance = false, showDate = false }: LedgerTransactionRowProps) {
  const { themeMode } = useAppTheme();
  const { amount, direction } = ledgerAmount(transaction);
  const description = transaction.nameOverride || transaction.descriptionOverride || transaction.description || 'Transaction';
  const category = transaction.categoryOverride || transaction.category || 'Uncategorised';
  const match = transferMatchPresentation(transaction, themeMode);
  const flags = [
    transaction.isSplitParent ? 'Split' : transaction.parentTransactionId != null ? 'Split item' : '',
    match?.label ?? '',
  ].filter(Boolean);

  const sourceDescription = transaction.descriptionOverride || transaction.description;

  return <LedgerTransactionCard description={description} category={category} provider={transaction.provider}
    accountNumber={transaction.accountNumber} amount={amount} direction={direction}
    originalDescription={transaction.nameOverride && transaction.nameOverride !== sourceDescription ? sourceDescription : undefined}
    date={showDate ? transaction.date : undefined} balance={showBalance ? transaction.balance : undefined}
    flags={flags} emphasis={match?.style} rowRef={rowRef} onPress={onPress} />;
}

interface LedgerTransactionCardProps {
  description: string;
  category: string;
  provider: string;
  accountNumber?: string | null;
  amount: number | null;
  direction: 'in' | 'out' | 'unknown';
  date?: string;
  balance?: number | null;
  originalDescription?: string;
  flags?: string[];
  emphasis?: StyleProp<ViewStyle>;
  rowRef?: Ref<View>;
  onPress?: () => void;
}

/** Shared transaction presentation. Without an action it is a read-only card, not a button. */
export function LedgerTransactionCard({ description, category, provider, accountNumber, amount, direction, date, balance,
  originalDescription, flags, emphasis, rowRef, onPress }: LedgerTransactionCardProps) {
  const { colors } = useAppTheme();
  const metadata = [category, bankProviderPresentation(provider).label, ledgerAccountSuffix(accountNumber ?? '')].filter(Boolean).join(' · ');
  const sign = amount ? direction === 'in' ? '+' : direction === 'out' ? '−' : '' : '';
  const content = (
    <>
      <BankProviderIcon provider={provider} />
      <View style={styles.copy}>
        <View style={styles.titleRow}>
          <Text style={[styles.title, { color: colors.text }]}>{description}</Text>
          <Text style={[styles.amount, { color: transactionAmountColor(direction, colors) }]}>{sign}{formatMoney(amount)}</Text>
        </View>
        {originalDescription !== undefined ? (
          <Text style={[typography.caption, { color: colors.muted }]}>Description · {originalDescription}</Text>
        ) : null}
        <Text style={[typography.caption, { color: colors.muted }]}>{metadata}</Text>
        {date ? <Text style={[typography.caption, { color: colors.muted }]}>{ledgerDateLabel(date.slice(0, 10))}</Text> : null}
        {balance != null ? (
          <Text style={[typography.caption, { color: colors.muted }]}>Balance · {formatMoney(balance)}</Text>
        ) : null}
        {flags?.length ? (
          <View style={styles.flags}>
            {flags.map((flag) => <Text key={flag} style={[styles.flag, { color: colors.muted, backgroundColor: colors.surfaceRaised }]}>{flag}</Text>)}
          </View>
        ) : null}
      </View>
    </>
  );
  return (
    <Panel style={[styles.panel, emphasis]}>
      {onPress ? (
        <Pressable ref={rowRef} accessibilityRole="button" onPress={onPress} style={({ pressed }) => [styles.main, pressed && styles.pressed]}>
          {content}
        </Pressable>
      ) : <View style={styles.main}>{content}</View>}
    </Panel>
  );
}

const styles = StyleSheet.create({
  panel: { padding: spacing.md },
  main: { flexDirection: 'row', gap: spacing.md, alignItems: 'flex-start' },
  pressed: { opacity: 0.75 },
  copy: { flex: 1, gap: spacing.xs },
  titleRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', columnGap: spacing.sm },
  title: { ...typography.contentHeading, flexGrow: 1, flexShrink: 1 },
  amount: { ...typography.contentHeading, fontVariant: ['tabular-nums'] },
  flags: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.xs },
  flag: { ...typography.compactLabel, borderRadius: radius.sm, paddingHorizontal: spacing.sm, paddingVertical: 2 },
});
