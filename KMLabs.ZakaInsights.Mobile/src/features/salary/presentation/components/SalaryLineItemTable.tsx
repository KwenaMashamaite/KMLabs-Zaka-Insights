import { Text, View } from 'react-native';
import { PaySlipItem } from '../../models/SalaryApiTypes';
import { formatCurrency } from '../../viewmodels/useSalaryPayslipsViewModel';
import { SalaryStyles } from '../salaryStyles';

interface SalaryLineItemTableProps {
  items: PaySlipItem[];
  styles: SalaryStyles;
}

export function SalaryLineItemTable({ items, styles }: SalaryLineItemTableProps) {
  return (
    <View style={styles.lineItemCard}>
      <View style={styles.lineItemHeading}><Text style={styles.lineItemHeadingText}>Description</Text><Text style={styles.lineItemHeadingText}>Amount</Text></View>
      {items.length === 0 ? <Text style={[styles.emptyCopy, { padding: 16 }]}>No line items are available for this section.</Text> : null}
      {items.map((item, index) => (
        <View key={`${item.id}-${item.name}`} style={[styles.lineItem, index === items.length - 1 && styles.lineItemLast]}>
          <Text numberOfLines={1} style={styles.lineItemName}>{item.name}</Text>
          <Text style={styles.lineItemAmount}>{formatCurrency(item.amount)}</Text>
        </View>
      ))}
    </View>
  );
}
