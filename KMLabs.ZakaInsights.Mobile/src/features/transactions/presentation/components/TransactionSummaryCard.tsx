import { StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionRecord } from '../../models/TransactionApiTypes';
import { formatDate, formatMoney } from '../../viewmodels/transactionFormatting';
import { ledgerAccountSuffix, ledgerAmount, transactionAmountColor } from '../../viewmodels/transactionLedgerPresentation';
import { TransactionMatchPanel } from './TransactionMatchPanel';

export function TransactionSummaryCard({ transaction, expanded = false, descriptionLabel = 'Imported description', currentCategory, categoryPlacement = 'row' }: {
  transaction: TransactionRecord;
  expanded?: boolean;
  descriptionLabel?: string;
  currentCategory?: string;
  categoryPlacement?: 'row' | 'inline';
}) {
  const { colors } = useAppTheme();
  const name = transaction.nameOverride || transaction.descriptionOverride || transaction.description;
  const amount = ledgerAmount(transaction);
  const signedAmount = amount.amount == null ? '—'
    : (amount.direction === 'in' ? '+' : amount.direction === 'out' ? '−' : '') + formatMoney(amount.amount);
  const importedDescription = transaction.originalDescription || transaction.description;
  const accountSuffix = ledgerAccountSuffix(transaction.accountNumber);
  const dateAndAccount = [formatDate(transaction.date), accountSuffix].filter(Boolean).join(' · ');

  return (
    <TransactionMatchPanel transaction={transaction} style={layout.summary}>
      <View style={layout.summaryRow}>
        <View style={layout.identity}>
          <BankProviderIcon provider={transaction.provider} />
          <View style={layout.providerCopy}>
            <Text style={[typography.contentHeading, { color: colors.text }]}>{bankProviderPresentation(transaction.provider).label}</Text>
            <Text style={[typography.caption, { color: colors.muted }]}>{dateAndAccount}</Text>
          </View>
        </View>
        <Text style={[layout.amount, { color: transactionAmountColor(amount.direction, colors) }]}>{signedAmount}</Text>
      </View>
      <View style={[layout.divider, { backgroundColor: colors.softBorder }]} />
      <View style={layout.description}>
        <Text style={[typography.caption, { color: colors.muted }]}>{descriptionLabel}</Text>
        <Text style={[typography.contentHeading, { color: colors.text }]}>{importedDescription}</Text>
      </View>
      {expanded && name !== importedDescription ? (
        <View style={layout.description}>
          <Text style={[typography.caption, { color: colors.muted }]}>{transaction.nameOverride ? 'Transaction name' : 'Edited description'}</Text>
          <Text style={[typography.body, { color: colors.text }]}>{name}</Text>
        </View>
      ) : null}
      {currentCategory !== undefined ? (categoryPlacement === 'inline' ? (
        <View style={layout.categoryInline}>
          <ControlIcon name="category" color={colors.informationText} size={24} />
          <Text accessibilityLabel={`Current category: ${currentCategory}`}
            style={[typography.compactLabel, layout.categoryText, { color: colors.informationText }]}>{currentCategory}</Text>
        </View>
      ) : (
        <>
          <View style={[layout.divider, { backgroundColor: colors.softBorder }]} />
          <View style={layout.financialRow}>
            <Text style={[typography.caption, { color: colors.muted }]}>Current category</Text>
            <View style={layout.category}>
              <ControlIcon name="category" color={colors.muted} size={26} />
              <Text style={[layout.categoryValue, { color: colors.text }]}>{currentCategory}</Text>
            </View>
          </View>
        </>
      )) : null}
      {expanded && (transaction.fee != null || (transaction.balance != null && transaction.accountNumber)) ? (
        <>
          <View style={[layout.divider, { backgroundColor: colors.softBorder }]} />
          {transaction.fee != null ? (
            <View style={layout.financialRow}>
              <Text style={[typography.caption, { color: colors.muted }]}>Fee</Text>
              <Text style={[layout.amount, { color: colors.text }]}>{formatMoney(transaction.fee)}</Text>
            </View>
          ) : null}
          {transaction.balance != null && transaction.accountNumber ? (
            <View style={layout.financialRow}>
              <Text style={[typography.caption, { color: colors.muted }]}>Balance</Text>
              <Text style={[layout.amount, { color: colors.text }]}>{formatMoney(transaction.balance)}</Text>
            </View>
          ) : null}
        </>
      ) : null}
    </TransactionMatchPanel>
  );
}

const layout = StyleSheet.create({
  summary: { gap: spacing.sm },
  summaryRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  identity: { flexDirection: 'row', alignItems: 'center', flexGrow: 1, flexShrink: 1, flexBasis: 150, gap: spacing.sm },
  providerCopy: { flex: 1, minWidth: 0, gap: spacing.xs },
  amount: { ...typography.contentHeading, marginLeft: 'auto', maxWidth: '100%', textAlign: 'right', fontVariant: ['tabular-nums'] },
  description: { gap: spacing.xs },
  divider: { height: StyleSheet.hairlineWidth },
  category: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, marginLeft: 'auto', flexShrink: 1 },
  categoryInline: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  categoryText: { flexShrink: 1 },
  categoryValue: { ...typography.contentHeading, textAlign: 'right', flexShrink: 1 },
  financialRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
});
