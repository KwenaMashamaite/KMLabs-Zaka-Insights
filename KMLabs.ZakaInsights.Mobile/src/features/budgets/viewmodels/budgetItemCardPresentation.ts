import type { BudgetItem } from '../models/BudgetItem';

type BudgetItemAmounts = Pick<BudgetItem, 'amount' | 'spentAmount' | 'isMinimumAmount' | 'isSystemGenerated'>;

export function budgetItemCardPresentation({ amount, spentAmount, isMinimumAmount, isSystemGenerated }: BudgetItemAmounts) {
  if (isSystemGenerated || !Number.isFinite(amount) || !Number.isFinite(spentAmount) || amount < 0) return null;
  const difference = Math.abs(amount - spentAmount);
  const progress = amount > 0 ? Math.max(0, Math.min(100, spentAmount / amount * 100)) : null;
  if (isMinimumAmount) {
    return spentAmount >= amount
      ? { status: 'Target reached', differenceLabel: 'Above minimum', difference, progress, tone: 'success' as const }
      : { status: 'Below minimum', differenceLabel: 'To reach target', difference, progress, tone: 'warning' as const };
  }
  if (spentAmount > amount) return { status: 'Over limit', differenceLabel: 'Over by', difference, progress, tone: 'error' as const };
  if (spentAmount === amount) return { status: 'At limit', differenceLabel: 'Remaining', difference, progress, tone: 'warning' as const };
  return { status: 'Within limit', differenceLabel: 'Remaining', difference, progress, tone: 'success' as const };
}
