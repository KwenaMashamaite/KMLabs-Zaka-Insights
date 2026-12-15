import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { PaySlipItem } from '../../models/SalaryApiTypes';
import { formatCurrency } from '../../viewmodels/salaryPayslipList';

interface SalaryLineItemTableProps {
  items: PaySlipItem[];
  title: string;
}

export function SalaryLineItemTable({ items, title }: SalaryLineItemTableProps) {
  const { colors } = useAppTheme();

  if (!items.length) return <FeedbackNotice title={`No ${title.toLowerCase()} line items`}
    message="This payslip has no imported line items for this section." tone="info" variant="panel" />;

  return (
    <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{title}</Text>
      <View style={styles.row}>
        <Text style={[typography.compactLabel, styles.name, { color: colors.muted }]}>Description</Text>
        <Text style={[typography.compactLabel, { color: colors.muted }]}>Amount</Text>
      </View>
      {items.map((item, index) => (
        <View key={`${item.id}:${index}`} style={[styles.row, styles.line, { borderTopColor: colors.softBorder }]}>
          <View style={styles.name}>
            <Text style={[typography.body, { color: colors.text }]}>{item.name}</Text>
            {item.description && item.description !== item.name ? <Text style={[typography.caption, { color: colors.muted }]}>{item.description}</Text> : null}
          </View>
          <Text style={[typography.body, { color: colors.text }]}>{formatCurrency(item.amount)}</Text>
        </View>
      ))}
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'baseline', gap: spacing.sm },
  line: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  name: { flex: 1 },
});
