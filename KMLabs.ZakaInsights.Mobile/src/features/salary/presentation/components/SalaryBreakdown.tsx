import { StyleSheet, Text, View } from 'react-native';
import type { AppArtworkName } from '../../../../shared/components/AppArtwork';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { PaySlip, SalaryBreakdownBasis } from '../../models/SalaryApiTypes';
import { presentPayslipBreakdown } from '../../viewmodels/salaryPayslipDetails';
import { SalaryLineItemRow } from './SalaryLineItemRow';

interface SalaryBreakdownProps {
  basis: SalaryBreakdownBasis;
  paySlip: PaySlip;
}

export function SalaryBreakdown({ basis, paySlip }: SalaryBreakdownProps) {
  const { colors } = useAppTheme();
  const { entries, mismatched } = presentPayslipBreakdown(paySlip, basis);
  const marker = (primary: boolean) => primary ? colors.informationText
    : basis === 'ctc' ? colors.feedback.success.border : colors.feedback.error.border;
  const artwork = (primary: boolean): AppArtworkName => primary ? 'wallet' : basis === 'ctc' ? 'accounts' : 'receipt';
  const basisLabel = basis === 'ctc' ? 'CTC' : 'gross pay';

  return (
    <Panel style={styles.stack}>
      {entries.length > 0 ? (
        <>
          <View style={styles.bar} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
            {entries.map((item) => <View key={item.name} style={{ flex: item.barShare, backgroundColor: marker(item.primary) }} />)}
          </View>
          <View>
            {entries.map((item, index) => (
              <SalaryLineItemRow key={item.name} label={item.name} amount={item.amount} artwork={artwork(item.primary)}
                description={item.totalShare === null ? null : `${item.totalShare.toLocaleString('en-ZA', {
                  style: 'percent', minimumFractionDigits: 1, maximumFractionDigits: 1,
                })} of ${basisLabel}`} marker={marker(item.primary)} divided={index > 0} />
            ))}
          </View>
          {mismatched ? (
            <Text style={[typography.caption, { color: colors.muted }]}>
              The bar compares the amounts shown. They don’t add up to the payslip total.
            </Text>
          ) : null}
        </>
      ) : <Text style={[typography.body, { color: colors.muted }]}>No breakdown amounts are available for this basis.</Text>}
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  bar: { flexDirection: 'row', gap: 2, height: 16, borderRadius: radius.round, overflow: 'hidden' },
});
