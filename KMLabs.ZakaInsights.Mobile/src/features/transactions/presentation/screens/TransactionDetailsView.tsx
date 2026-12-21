import { TransactionMatchPanel } from '../components/TransactionMatchPanel';
import { useRecordBack } from '../../../../application/navigation/useRecordBack';
import type { RecordReturnTab } from '../../../../application/navigation/workspaceBack';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { formatDate, formatMoney } from '../../viewmodels/transactionFormatting';
import { ledgerAccountSuffix, ledgerAmount, transactionAmountColor } from '../../viewmodels/transactionLedgerPresentation';

interface TransactionDetailsViewProps {
  navigation: Pick<NativeStackNavigationProp<TransactionStackParamList, 'Details'>, 'goBack' | 'getState' | 'getParent'>;
  transaction: TransactionRecord;
  returnTab?: RecordReturnTab;
}

export function TransactionDetailsView({ navigation, transaction, returnTab }: TransactionDetailsViewProps) {
  const { colors } = useAppTheme();
  const goBack = useRecordBack(navigation, returnTab);
  const name = transaction.nameOverride || transaction.descriptionOverride || transaction.description;
  const amount = ledgerAmount(transaction);
  const signedAmount = amount.amount == null ? '—'
    : (amount.direction === 'in' ? '+' : amount.direction === 'out' ? '−' : '') + formatMoney(amount.amount);
  const details = [
    ['Date', formatDate(transaction.date)],
    ['Provider', transaction.provider],
    ['Account', ledgerAccountSuffix(transaction.accountNumber) || '—'],
    ['Money in', formatMoney(transaction.moneyIn)],
    ['Money out', formatMoney(transaction.moneyOut)],
    ['Fee', formatMoney(transaction.fee)],
    ['Category', transaction.categoryOverride || transaction.category || 'Uncategorised'],
    ...(transaction.balance != null && transaction.accountNumber ? [['Balance', formatMoney(transaction.balance)]] : []),
    ['Original description', transaction.originalDescription || transaction.description],
  ];

  return (
    <Screen header={<ScreenHeader title="Transaction details" description="Review the amount, account and category for this transaction." onBack={goBack} />}>
      <TransactionMatchPanel transaction={transaction} style={styles.summary}>
        <Text style={[styles.name, { color: colors.text }]}>{name}</Text>
        <Text style={[styles.amount, { color: transactionAmountColor(amount.direction, colors) }]}>{signedAmount}</Text>
        <Text style={[typography.caption, { color: colors.muted }]}>{transaction.provider} · {ledgerAccountSuffix(transaction.accountNumber)}</Text>
      </TransactionMatchPanel>
      <Panel>
        {details.map(([label, value], index) => (
          <View key={label} style={[styles.row, index > 0 && { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }]}>
            <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
            <Text style={[styles.value, { color: colors.text }]}>{value}</Text>
          </View>
        ))}
      </Panel>
    </Screen>
  );
}

const styles = StyleSheet.create({
  summary: { marginBottom: spacing.md, gap: spacing.xs },
  name: { ...typography.contentHeading },
  amount: { ...typography.screenTitle },
  row: { gap: spacing.xs, paddingVertical: spacing.sm },
  value: { ...typography.body, fontWeight: '600' },
});
