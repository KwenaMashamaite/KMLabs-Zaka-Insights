import type { SavingsGoal } from '../models/SavingsGoal';

export function canCloseSavingsGoal(goal: Pick<SavingsGoal, 'status' | 'savedAmount' | 'targetAmount'>): boolean {
  return goal.status.toLowerCase() === 'in progress' && Number.isFinite(goal.targetAmount) && goal.targetAmount > 0
    && Number.isFinite(goal.savedAmount) && goal.savedAmount >= goal.targetAmount;
}

export function confirmedClosedGoal(selected: Pick<SavingsGoal, 'id' | 'accountNumber'>, result?: SavingsGoal): result is SavingsGoal {
  return !!result && result.id === selected.id && result.accountNumber === selected.accountNumber
    && result.status === 'Met' && typeof result.completedAtUtc === 'string' && Number.isFinite(Date.parse(result.completedAtUtc))
    && Array.isArray(result.targets);
}
