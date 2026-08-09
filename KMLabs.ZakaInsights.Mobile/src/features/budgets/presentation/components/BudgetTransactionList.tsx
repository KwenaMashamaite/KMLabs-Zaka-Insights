import { Text, View } from 'react-native';
import { BudgetTransaction } from '../../models/BudgetTransaction';
import { formatCurrency, formatShortDate, transactionAmount } from '../../viewmodels/budgetFormatting';
import { BudgetStyles } from '../budgetStyles';

interface BudgetTransactionListProps {
  styles: BudgetStyles;
  transactions: BudgetTransaction[];
}

export function BudgetTransactionList({ styles, transactions }: BudgetTransactionListProps) {
  return <View style={styles.transactionList}>{transactions.map((transaction, index) => <View key={`${transaction.date}-${transaction.description}-${index}`} style={[styles.transactionRow, index === transactions.length - 1 && styles.transactionRowLast]}><View style={styles.transactionCopy}><Text numberOfLines={1} style={styles.transactionDescription}>{transaction.description}</Text><Text style={styles.transactionMeta}>{formatShortDate(transaction.date)} · {transaction.category || 'No category'}{transaction.name ? ` · ${transaction.name}` : ''}</Text></View><Text style={styles.transactionAmount}>{transaction.isMoneyIn ? '+' : '−'} {formatCurrency(transactionAmount(transaction.amount))}</Text></View>)}</View>;
}
