import { Ref } from 'react';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { Pressable, Text, View } from 'react-native';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { absoluteAmountFor, formatMoney, formatShortDate } from '../../viewmodels/transactionFormatting';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { transferMatchPresentation } from '../../viewmodels/transferMatchPresentation';
import { TransactionStyles } from '../transactionStyles';

interface TransactionRowProps {
  styles: TransactionStyles;
  transaction: TransactionRecord;
  onPress: () => void;
  onSplit?: () => void;
  rowRef?: Ref<View>;
}

export function TransactionRow({ styles, transaction, onPress, onSplit, rowRef }: TransactionRowProps) {
  const { themeMode } = useAppTheme();
  const match = transferMatchPresentation(transaction, themeMode);
  const isMoneyIn = (transaction.moneyIn ?? 0) > 0;
  const description = transaction.nameOverride || transaction.descriptionOverride || transaction.description;
  const category = transaction.categoryOverride || transaction.category;
  return <Pressable ref={rowRef} accessibilityRole="button" onPress={onPress} style={[styles.transactionCard, match?.style]}>
    <View style={styles.transactionCardHeader}>
      <BankProviderIcon provider={transaction.provider} />
      <Text style={[styles.transactionDescription, { marginLeft: 8 }]}>{description}</Text>
      <Text style={[styles.transactionAmount, isMoneyIn && styles.positiveValue]}>{isMoneyIn ? '+' : '−'}{formatMoney(absoluteAmountFor(transaction))}</Text>
    </View>
    <Text style={styles.transactionMeta}>{category} · {bankProviderPresentation(transaction.provider).label} · {formatShortDate(transaction.date)}</Text>
    {match ? <Text style={styles.transactionMeta}>{match.label}</Text> : null}
    {onSplit ? <View style={styles.transactionActions}><Pressable onPress={onSplit} style={styles.miniAction}><Text style={styles.miniActionText}>{transaction.isSplitParent ? 'Manage split' : 'Split'}</Text></Pressable></View> : null}
  </Pressable>;
}
