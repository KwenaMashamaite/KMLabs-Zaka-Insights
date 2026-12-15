import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { PaySlip, SalaryBreakdownBasis } from '../../models/SalaryApiTypes';
import { payslipBreakdown } from '../../viewmodels/salaryPayslipDetails';
import { formatCurrency } from '../../viewmodels/salaryPayslipList';

interface SalaryBreakdownProps {
  basis: SalaryBreakdownBasis;
  paySlip: PaySlip;
}

export function SalaryBreakdown({ basis, paySlip }: SalaryBreakdownProps) {
  const { colors } = useAppTheme();
  const { total, entries } = payslipBreakdown(paySlip, basis);
  const parts = entries.reduce((sum, item) => sum + item.amount, 0);
  const palette = [colors.positive, colors.informationText];

  return (
    <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{basis === 'ctc' ? 'CTC total' : 'Gross total'}</Text>
      <Text style={[typography.sectionTitle, { color: colors.text }]}>{formatCurrency(total)}</Text>
      {parts > 0 ? (
        <>
          <View style={styles.bar} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
            {entries.map((item, index) => <View key={item.name} style={{ flex: item.amount / parts, backgroundColor: palette[index] }} />)}
          </View>
          {entries.map((item, index) => (
            <View key={item.name} style={styles.row}>
              <View style={[styles.dot, { backgroundColor: palette[index] }]} />
              <Text style={[typography.body, styles.copy, { color: colors.text }]}>{item.name}</Text>
              <Text style={[typography.body, { color: colors.text }]}>{formatCurrency(item.amount)}</Text>
            </View>
          ))}
          {Math.abs(parts - total) >= 0.01 ? <Text style={[typography.caption, { color: colors.muted }]}>The listed portions differ from the imported total.</Text> : null}
        </>
      ) : <Text style={[typography.body, { color: colors.muted }]}>No breakdown amounts are available for this basis.</Text>}
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  bar: { flexDirection: 'row', height: 18, borderRadius: radius.round, overflow: 'hidden' },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  dot: { width: 8, height: 8, borderRadius: radius.round },
  copy: { flex: 1 },
});
