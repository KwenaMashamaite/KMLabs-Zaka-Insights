import { Ref } from 'react';
import { Pressable, Text, View } from 'react-native';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { absoluteAmountFor, formatMoney, formatShortDate } from '../../viewmodels/transactionFormatting';
import { TransactionStyles } from '../transactionStyles';

interface TransactionRowProps {
  styles: TransactionStyles;
  transaction: TransactionRecord;
  onPress: () => void;
  onSplit?: () => void;
  rowRef?: Ref<View>;
}

export function TransactionRow({ styles, transaction, onPress, onSplit, rowRef }: TransactionRowProps) {
  const isMoneyIn = (transaction.moneyIn ?? 0) > 0;
  const description = transaction.nameOverride || transaction.descriptionOverride || transaction.description;
  const category = transaction.categoryOverride || transaction.category;
  return <Pressable ref={rowRef} accessibilityRole="button" onPress={onPress} style={styles.transactionCard}>
    <View style={styles.transactionCardHeader}>
      <Text numberOfLines={2} style={styles.transactionDescription}>{description}</Text>
      <Text style={[styles.transactionAmount, isMoneyIn && styles.positiveValue]}>{isMoneyIn ? '+' : '−'}{formatMoney(absoluteAmountFor(transaction))}</Text>
    </View>
    <Text style={styles.transactionMeta}>{category} · {transaction.provider} · {formatShortDate(transaction.date)}</Text>
    {transaction.isMatchedInternalTransfer ? <Text style={styles.transactionMeta}>Matched internal transfer</Text> : null}
    {onSplit ? <View style={styles.transactionActions}><Pressable onPress={onSplit} style={styles.miniAction}><Text style={styles.miniActionText}>{transaction.isSplitParent ? 'Manage split' : 'Split'}</Text></Pressable></View> : null}
  </Pressable>;
}
