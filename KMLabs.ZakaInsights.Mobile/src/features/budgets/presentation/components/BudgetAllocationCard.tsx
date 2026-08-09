import { Text, View } from 'react-native';
import { Budget } from '../../models/Budget';
import { BudgetStyles } from '../budgetStyles';
import { formatCurrency, formatDayMonth } from '../../viewmodels/budgetFormatting';

interface BudgetAllocationCardProps {
  budget: Budget | null;
  budgetedAmount: number;
  remainingAmount: number;
  styles: BudgetStyles;
}

export function BudgetAllocationCard({ budget, budgetedAmount, remainingAmount, styles }: BudgetAllocationCardProps) {
  if (!budget) {
    return null;
  }

  const budgetedPercentage = budget.amount > 0 ? Math.min(100, budgetedAmount / budget.amount * 100) : 0;
  return <View style={styles.allocationCard}>
    <View style={styles.allocationHeader}><Text style={styles.allocationLabel}>{formatMonthLabel(budget.month)} BUDGET</Text><Text style={styles.allocationRange}>{formatDayMonth(budget.periodStartDate)} – {formatDayMonth(budget.periodEndDate)}</Text></View>
    <View style={{ gap: 4 }}><Text style={styles.allocationValueLabel}>Available to budget</Text><Text style={styles.allocationValue}>{formatCurrency(budget.amount)}</Text></View>
    <View style={styles.allocationProgress}><View style={[styles.allocationProgressFill, { width: `${budgetedPercentage}%` }]} /></View>
    <View style={styles.allocationStats}><View style={styles.allocationStat}><Text style={styles.allocationStatLabel}>Budgeted</Text><Text style={styles.allocationStatValue}>{formatCurrency(budgetedAmount)}</Text><Text style={styles.allocationStatPercent}>{budgetedPercentage.toFixed(1)}%</Text></View><View style={[styles.allocationStat, styles.allocationStatDivider]}><Text style={styles.allocationStatLabel}>Remaining</Text><Text style={styles.allocationStatValue}>{formatCurrency(remainingAmount)}</Text><Text style={styles.allocationStatPercent}>{Math.max(0, 100 - budgetedPercentage).toFixed(1)}%</Text></View></View>
  </View>;
}

function formatMonthLabel(value: string): string {
  return new Date(value).toLocaleDateString('en-ZA', { month: 'long' }).toUpperCase();
}
