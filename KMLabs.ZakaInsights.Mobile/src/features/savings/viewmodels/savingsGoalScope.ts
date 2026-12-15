import type { SavingsAccount } from '../models/SavingsAccount';
import type { SavingsGoal } from '../models/SavingsGoal';

export function savingsGoalAccount(goal: SavingsGoal, accounts: SavingsAccount[]): SavingsAccount | undefined {
  const matching = accounts.filter((account) => account.accountNumber === goal.accountNumber);
  if (matching.length === 1) return matching[0];
  const label = goal.accountName.trim().toLowerCase();
  const named = matching.filter((row) => row.accountName.trim().toLowerCase() === label || row.displayName.trim().toLowerCase() === label);
  return named.length === 1 ? named[0] : undefined;
}

export function filterSavingsGoals(goals: SavingsGoal[], accounts: SavingsAccount[], accountKey: string | null, search: string): SavingsGoal[] {
  const query = search.trim().toLowerCase();
  return goals.filter((goal) => {
    if (accountKey === null) {
      if (!accounts.some((account) => account.accountNumber === goal.accountNumber)) return false;
    } else {
      const account = savingsGoalAccount(goal, accounts);
      if (!account || JSON.stringify([account.provider, account.accountNumber]) !== accountKey) return false;
    }
    return !query || `${goal.name} ${goal.status} ${goal.accountName}`.toLowerCase().includes(query);
  });
}

export function savingsGoalProgress(saved: number, target: number): number {
  return target > 0 ? Math.max(0, Math.min(100, saved / target * 100)) : 0;
}
