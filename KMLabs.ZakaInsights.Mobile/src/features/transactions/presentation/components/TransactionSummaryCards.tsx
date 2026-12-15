import { Text, useWindowDimensions, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { spacing } from '../../../../theme/layoutTokens';
import { TransactionSummary } from '../../models/TransactionApiTypes';
import { formatCompactMoney } from '../../viewmodels/transactionFormatting';
import { TransactionStyles } from '../transactionStyles';

interface TransactionSummaryCardsProps {
  styles: TransactionStyles;
  summaries: TransactionSummary[];
  sharedPanels?: boolean;
}

export function TransactionSummaryCards({ styles, summaries, sharedPanels = false }: TransactionSummaryCardsProps) {
  const { fontScale } = useWindowDimensions();
  const ordered = ['IN', 'OUT', 'FEES'].map((name) =>
    summaries.find((summary) => summary.name.toUpperCase() === name) ?? { name, total: 0, items: [] });
  const Card = sharedPanels ? Panel : View;

  return (
    <View style={[styles.summaryRow, sharedPanels && fontScale >= 1.5 && { flexDirection: 'column' }]}>
      {ordered.map((summary) => (
        <Card key={summary.name} style={sharedPanels ? { flex: fontScale >= 1.5 ? undefined : 1, padding: spacing.md } : styles.summaryCard}>
          <Text style={styles.summaryLabel}>{summary.name}</Text>
          <Text style={[styles.summaryValue, summary.name === 'IN' && styles.positiveValue]}>
            {formatCompactMoney(summary.total)}
          </Text>
        </Card>
      ))}
    </View>
  );
}
