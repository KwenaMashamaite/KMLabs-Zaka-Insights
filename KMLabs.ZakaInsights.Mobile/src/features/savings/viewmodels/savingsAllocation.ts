import type { SavingsGoal } from '../models/SavingsGoal';

export interface SavingsAllocationRequest {
  useAutomaticAllocation: boolean;
  autoCommitAllocations: boolean;
  allocations: { targetId: number; amount: number }[];
}

const cents = (x: number) => Math.round(x * 100);

export function eligibleAllocationTargets(goal: SavingsGoal) {
  return goal.targets.filter((row) => cents(row.targetAmount) > cents(row.savedAmount))
    .sort((a, b) => a.targetAmount - b.targetAmount || a.targetDate.localeCompare(b.targetDate)
      || a.createdAtUtc.localeCompare(b.createdAtUtc) || a.name.localeCompare(b.name));
}

export function projectedAllocations(goal: SavingsGoal) {
  let remaining = Math.max(0, cents(goal.allocationBudget));
  return eligibleAllocationTargets(goal).flatMap((target) => {
    const amount = Math.min(remaining, cents(target.targetAmount) - cents(target.savedAmount));
    remaining -= amount;
    return amount > 0 ? [{ targetId: target.id, amount: amount / 100 }] : [];
  });
}

export function manualAllocation(goal: SavingsGoal, drafts: Record<number, string>, targetId?: number) {
  const targets = eligibleAllocationTargets(goal);
  const allocations: SavingsAllocationRequest['allocations'] = [];
  let total = 0;
  for (const [raw, draft] of Object.entries(drafts)) {
    const cleaned = draft.trim().replace(',', '.');
    if (!cleaned) continue;
    if (!/^\d+(?:\.\d{1,2})?$/.test(cleaned)) return { error: 'Enter an amount of zero or more with no more than two decimal places.' } as const;
    const id = Number(raw), target = targets.find((item) => item.id === id), amount = cents(Number(cleaned));
    if (amount === 0) continue;
    if (!target || (targetId !== undefined && targetId !== id) || !Number.isSafeInteger(amount)) return { error: 'Choose an eligible target.' } as const;
    if (amount > cents(target.targetAmount) - cents(target.savedAmount)) return { error: 'An amount exceeds the remaining target.' } as const;
    total += amount;
    allocations.push({ targetId: id, amount: amount / 100 });
  }
  if (total > cents(goal.allocationBudget)) return { error: 'The total exceeds the amount available to allocate.' } as const;
  return { allocations, total: total / 100 } as const;
}
