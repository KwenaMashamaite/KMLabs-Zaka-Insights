import { Text, View } from 'react-native';
import { TransactionSummary } from '../../models/TransactionApiTypes';
import { formatCompactMoney } from '../../viewmodels/transactionFormatting';
import { TransactionStyles } from '../transactionStyles';

interface TransactionSummaryCardsProps {
  styles: TransactionStyles;
  summaries: TransactionSummary[];
}

export function TransactionSummaryCards({ styles, summaries }: TransactionSummaryCardsProps) {
  const ordered = ['IN', 'OUT', 'FEES'].map((name) => summaries.find((summary) => summary.name.toUpperCase() === name) ?? { name, total: 0, items: [] });
  return <View style={styles.summaryRow}>{ordered.map((summary) => <View key={summary.name} style={styles.summaryCard}><Text style={styles.summaryLabel}>{summary.name}</Text><Text style={[styles.summaryValue, summary.name === 'IN' && styles.positiveValue]}>{formatCompactMoney(summary.total)}</Text></View>)}</View>;
}
