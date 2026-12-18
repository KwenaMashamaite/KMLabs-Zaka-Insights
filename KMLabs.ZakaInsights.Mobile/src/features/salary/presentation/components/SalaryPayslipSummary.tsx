import { useState } from 'react';
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { PaySlip } from '../../models/PaySlip';
import { payslipBonus } from '../../viewmodels/salaryPayslipDetails';
import { formatCurrency } from '../../viewmodels/salaryPayslipList';

export function SalaryPayslipSummary({ paySlip }: { paySlip: PaySlip }) {
  const { colors } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const [width, setWidth] = useState(0);
  const bonus = payslipBonus(paySlip);
  const totals = [
    { label: 'Cost to company', value: paySlip.costToCompany },
    { label: 'Gross pay', value: paySlip.grossPay },
    { label: 'Total deductions', value: paySlip.totalDeductions },
  ];
  const longestAmount = Math.max(...totals.map(({ value }) => formatCurrency(value).length));
  const inline = width >= Math.max(273, (longestAmount * 8 + spacing.sm * 2) * 3) * fontScale;

  return (
    <Panel>
      <View onLayout={({ nativeEvent }) => setWidth(nativeEvent.layout.width)}>
        <View style={styles.hero}>
          <View style={styles.heroCopy}>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.informationText }]}>
              Take-home pay
            </Text>
            <Text style={[typography.display, styles.figure, { color: colors.text }]}>
              {formatCurrency(paySlip.nettPay)}
            </Text>
          </View>
          <View style={styles.artwork}>
            <AppArtwork name="salary" size={58} />
            <Text style={[typography.caption, styles.provider, { color: colors.muted }]}>
              {paySlip.provider ? `${paySlip.provider} payslip` : 'Payslip'}
            </Text>
          </View>
        </View>
        <View style={[styles.totals, inline && styles.totalsInline, { borderTopColor: colors.softBorder }]}>
          {totals.map(({ label, value }, index) => (
            <View key={label} style={[
              inline ? styles.totalColumn : styles.totalRow,
              index > 0 && (inline ? styles.columnDivider : styles.rowDivider),
              { borderColor: colors.softBorder },
            ]}>
              <Text style={[typography.caption, styles.totalLabel, { color: colors.muted }]}>{label}</Text>
              <Text style={[typography.compactLabel, styles.totalValue, { color: colors.text }]}>{formatCurrency(value)}</Text>
            </View>
          ))}
        </View>
        {bonus !== 0 ? (
          <View style={[styles.totalRow, styles.rowDivider, { borderColor: colors.softBorder }]}>
            <Text style={[typography.caption, styles.totalLabel, { color: colors.muted }]}>Bonus</Text>
            <Text style={[typography.compactLabel, styles.totalValue, { color: colors.text }]}>{formatCurrency(bonus)}</Text>
          </View>
        ) : null}
      </View>
    </Panel>
  );
}

const hairline = StyleSheet.hairlineWidth;
const styles = StyleSheet.create({
  hero: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.md, paddingBottom: spacing.md },
  heroCopy: { flexGrow: 1, flexShrink: 1, flexBasis: '62%', minWidth: 0, gap: spacing.xs },
  figure: { fontVariant: ['tabular-nums'] },
  artwork: { flexGrow: 1, flexShrink: 1, flexBasis: 72, minWidth: 0, alignItems: 'center', gap: spacing.xs },
  provider: { textAlign: 'center' },
  totals: { borderTopWidth: hairline },
  totalsInline: { flexDirection: 'row', paddingTop: spacing.md, gap: spacing.sm },
  totalColumn: { flex: 1, minWidth: 0, gap: spacing.xs },
  columnDivider: { borderLeftWidth: hairline, paddingLeft: spacing.sm },
  totalRow: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'baseline',
    columnGap: spacing.sm, rowGap: spacing.xs, paddingVertical: spacing.sm },
  rowDivider: { borderTopWidth: hairline },
  totalLabel: { flexShrink: 1 },
  totalValue: { flexShrink: 1, fontVariant: ['tabular-nums'] },
});
