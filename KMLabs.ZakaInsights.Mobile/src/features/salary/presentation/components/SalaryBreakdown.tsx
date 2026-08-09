import { Text, View } from 'react-native';
import { Circle, Svg } from 'react-native-svg';
import { AppColors } from '../../../../theme/appTheme';
import { SalaryBreakdownBasis, SalaryBreakdownItem, PaySlip } from '../../models/SalaryApiTypes';
import { formatCurrency } from '../../viewmodels/useSalaryPayslipsViewModel';
import { SalaryStyles } from '../salaryStyles';

interface SalaryBreakdownProps {
  basis: SalaryBreakdownBasis;
  colors: AppColors;
  paySlip: PaySlip;
  styles: SalaryStyles;
}

export function SalaryBreakdown({ basis, colors, paySlip, styles }: SalaryBreakdownProps) {
  const items = getBreakdownItems(paySlip, basis);
  const total = items.reduce((sum, item) => sum + item.amount, 0);
  const size = 166;
  const radius = 61;
  const circumference = 2 * Math.PI * radius;
  let offset = 0;

  return (
    <View style={styles.breakdownCard}>
      <View style={styles.breakdownRing}>
        <Svg height={size} rotation={-90} viewBox={`0 0 ${size} ${size}`} width={size}>
          <Circle cx={size / 2} cy={size / 2} fill="none" r={radius} stroke={colors.surface} strokeWidth={42} />
          {items.map((item, index) => {
            const length = total > 0 ? (item.amount / total) * circumference : 0;
            const circle = (
              <Circle
                cx={size / 2}
                cy={size / 2}
                fill="none"
                key={item.name}
                r={radius}
                stroke={getBreakdownColor(index, colors)}
                strokeDasharray={`${length} ${circumference - length}`}
                strokeDashoffset={-offset}
                strokeLinecap="butt"
                strokeWidth={42}
              />
            );
            offset += length;
            return circle;
          })}
        </Svg>
        <View style={styles.breakdownRingCenter}>
          <Text style={styles.breakdownRingLabel}>{basis === 'ctc' ? 'CTC total' : 'Gross total'}</Text>
          <Text style={styles.breakdownRingTotal}>{formatCurrency(total)}</Text>
        </View>
      </View>
      <View style={styles.breakdownLegend}>
        {items.map((item, index) => (
          <View key={item.name} style={styles.breakdownLegendRow}>
            <View style={[styles.breakdownLegendDot, { backgroundColor: getBreakdownColor(index, colors) }]} />
            <Text style={styles.breakdownLegendName}>{item.name}</Text>
            <Text style={styles.breakdownLegendAmount}>{formatCurrency(item.amount)}</Text>
          </View>
        ))}
      </View>
    </View>
  );
}

function getBreakdownItems(paySlip: PaySlip, basis: SalaryBreakdownBasis): SalaryBreakdownItem[] {
  if (basis === 'gross') {
    return [
      { amount: Math.max(0, paySlip.totalDeductions), name: 'Employee deductions' },
      { amount: Math.max(0, paySlip.nettPay), name: 'Nett pay' },
    ].filter((item) => item.amount > 0);
  }

  const ctc = Math.max(0, paySlip.costToCompany);
  const employerContributions = Math.min(ctc, Math.max(0, paySlip.costToCompanyItems.reduce((sum, item) => sum + item.amount, 0)));
  return [
    { amount: employerContributions, name: 'Employer contributions' },
    { amount: Math.max(0, ctc - employerContributions), name: 'Salary package' },
  ].filter((item) => item.amount > 0);
}

function getBreakdownColor(index: number, colors: AppColors): string {
  return index === 0 ? colors.text : index === 1 ? colors.muted : colors.border;
}
