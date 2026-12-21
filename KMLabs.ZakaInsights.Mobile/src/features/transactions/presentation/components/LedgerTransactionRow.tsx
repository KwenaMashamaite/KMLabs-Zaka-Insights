import type { Ref } from 'react';
import { Pressable, StyleSheet, Text, useWindowDimensions, View, type StyleProp, type ViewStyle } from 'react-native';
import Svg, { Path } from 'react-native-svg';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { formatMoney } from '../../viewmodels/transactionFormatting';
import { transferMatchPresentation } from '../../viewmodels/transferMatchPresentation';
import { ledgerAccountSuffix, ledgerAmount, ledgerCompactDateLabel, ledgerDateLabel, transactionAmountColor } from '../../viewmodels/transactionLedgerPresentation';
import { TransactionCategoryBadge } from './TransactionCategoryBadge';

interface LedgerTransactionRowProps {
  transaction: TransactionRecord;
  categoryIcon?: string;
  matchNumber?: number;
  onPress?: () => void;
  rowRef?: Ref<View>;
  showBalance?: boolean;
  showDate?: boolean;
  compactSortMetadata?: boolean;
}

export function LedgerTransactionRow({ transaction, categoryIcon, matchNumber, onPress, rowRef, showBalance = false, showDate = false, compactSortMetadata = false }: LedgerTransactionRowProps) {
  const { themeMode } = useAppTheme();
  const { amount, direction } = ledgerAmount(transaction);
  const description = transaction.nameOverride?.trim() || transaction.descriptionOverride || transaction.description || 'Transaction';
  const category = transaction.categoryOverride || transaction.category || 'Uncategorised';
  const match = transferMatchPresentation(transaction, themeMode);
  const splitLabel = transaction.isSplitParent ? 'Split' : transaction.parentTransactionId != null ? 'Split item' : undefined;

  return <LedgerTransactionCard description={description} category={category} categoryIcon={categoryIcon} provider={transaction.provider}
    accountNumber={transaction.accountNumber} amount={amount} direction={direction}
    date={showDate ? transaction.date : undefined} balance={showBalance ? transaction.balance : undefined} compactSortMetadata={compactSortMetadata}
    splitLabel={splitLabel} matchNumber={matchNumber} transferLabel={match?.label} transferColor={match && 'foreground' in match ? match.foreground : undefined}
    emphasis={match?.style && { ...match.style, borderColor: match.style.borderStartColor }}
    rowRef={rowRef} onPress={onPress} />;
}

interface LedgerTransactionCardProps {
  description: string;
  category: string;
  categoryIcon?: string;
  provider: string;
  accountNumber?: string | null;
  amount: number | null;
  direction: 'in' | 'out' | 'unknown';
  date?: string;
  balance?: number | null;
  compactSortMetadata?: boolean;
  splitLabel?: string;
  transferLabel?: string;
  matchNumber?: number;
  transferColor?: string;
  emphasis?: StyleProp<ViewStyle>;
  rowRef?: Ref<View>;
  onPress?: () => void;
}

/** Shared transaction presentation. Without an action it is a read-only card, not a button. */
export function LedgerTransactionCard({ description, category, categoryIcon, provider, accountNumber, amount, direction, date, balance, compactSortMetadata = false,
  splitLabel, transferLabel, matchNumber, transferColor, emphasis, rowRef, onPress }: LedgerTransactionCardProps) {
  const { colors } = useAppTheme();
  const metadata = [bankProviderPresentation(provider).label, ledgerAccountSuffix(accountNumber ?? '')].filter(Boolean).join(' · ');
  const sign = amount ? direction === 'in' ? '+' : direction === 'out' ? '−' : '' : '';
  const matchForeground = transferColor ?? colors.muted;
  const { fontScale } = useWindowDimensions();
  const badgeSize = matchNumber == null ? 0 : Math.ceil(Math.max(20, 10 + String(matchNumber).length * 7) * Math.max(1, fontScale));
  const content = (
    <>
      <View style={styles.header}>
        <View style={styles.identity}>
          <BankProviderIcon provider={provider} />
          <Text style={[styles.provider, { color: colors.muted }]}>{metadata}</Text>
        </View>
        <View style={styles.trailing}>
          <Text style={[styles.amount, { color: transactionAmountColor(direction, colors) }]}>{sign}{formatMoney(amount)}</Text>
          {onPress ? <ControlIcon name="chevron-right" color={colors.muted} size={16} /> : null}
        </View>
      </View>
      <View style={styles.details}>
        <Text style={[styles.title, { color: colors.text }]}>{description}</Text>
        <TransactionCategoryBadge category={category} icon={categoryIcon} />
      </View>
      {compactSortMetadata && date ? <View style={[styles.sortMetadata, { borderTopColor: colors.softBorder }]}>
        <Text style={[typography.caption, styles.metadataDate, { color: colors.muted }]}>{ledgerCompactDateLabel(date)}</Text>
        {balance != null ? <Text style={[typography.caption, styles.metadataBalance, { color: colors.muted }]}>Balance {formatMoney(balance)}</Text> : null}
      </View> : <>
        {date ? <Text style={[typography.caption, { color: colors.muted }]}>{ledgerDateLabel(date.slice(0, 10))}</Text> : null}
        {balance != null ? <Text style={[typography.caption, { color: colors.muted }]}>Balance · {formatMoney(balance)}</Text> : null}
      </>}
      {splitLabel ? <View style={styles.flags}>
        <Text style={[styles.flag, { color: colors.muted, backgroundColor: colors.surfaceRaised }]}>{splitLabel}</Text>
      </View> : null}
      {transferLabel ? (
        <View style={[styles.transfer, { borderTopColor: colors.softBorder }]}>
          <Svg width={17} height={17} viewBox="0 0 24 24" accessible={false} importantForAccessibility="no">
            <Path d="M10 13a5 5 0 0 0 7.54.54l3-3A5 5 0 0 0 13.46 3.46L11.74 5.17M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.08 7.08l1.71-1.71"
              stroke={matchForeground} strokeWidth={2} strokeLinecap="round" fill="none" />
          </Svg>
          <Text style={[typography.caption, styles.transferText, { color: matchForeground }]}>{transferLabel}</Text>
          {matchNumber != null ? (
            <View style={[styles.matchBadge, {
              width: badgeSize, height: badgeSize, borderRadius: badgeSize / 2, borderColor: colors.softBorder,
            }]}>
              <Text accessibilityLabel={`Transfer match ${matchNumber}`} style={[styles.matchBadgeText, { color: matchForeground }]}>
                {matchNumber}
              </Text>
            </View>
          ) : null}
        </View>
      ) : null}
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
  main: { gap: spacing.sm },
  pressed: { opacity: 0.75 },
  header: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  identity: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, flexGrow: 1, flexShrink: 1, flexBasis: 136, minWidth: 0 },
  provider: { ...typography.caption, flexShrink: 1 },
  details: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.sm },
  title: { ...typography.contentHeading, flexBasis: 130, flexGrow: 1, flexShrink: 1, minWidth: 0 },
  trailing: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, marginStart: 'auto', maxWidth: '100%' },
  amount: { ...typography.contentHeading, fontVariant: ['tabular-nums'], flexShrink: 1, textAlign: 'right' },
  sortMetadata: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'baseline',
    gap: spacing.sm, borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  metadataDate: { flexShrink: 1 },
  metadataBalance: { marginStart: 'auto', textAlign: 'right', flexShrink: 1, fontVariant: ['tabular-nums'] },
  flags: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.xs },
  flag: { ...typography.compactLabel, borderRadius: radius.sm, paddingHorizontal: spacing.sm, paddingVertical: 2 },
  transfer: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  transferText: { flexShrink: 1 },
  matchBadge: { marginStart: 'auto', alignItems: 'center', justifyContent: 'center', borderWidth: StyleSheet.hairlineWidth },
  matchBadgeText: { ...typography.compactLabel, fontVariant: ['tabular-nums'] },
});
