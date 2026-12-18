import type { BudgetItem } from '../models/BudgetItem';
import { isUnallocated } from './budgetWorkspaceData';

export type BudgetHealthSide = 'over' | 'under';

function compareImpact(left: BudgetHealthImpact, right: BudgetHealthImpact) {
  return Math.abs(right.variance) - Math.abs(left.variance) || left.name.localeCompare(right.name) || left.id - right.id;
}

export interface BudgetHealthImpact {
  id: number;
  name: string;
  icon: string;
  actual: number;
  planned: number;
  variance: number;
  unallocated: boolean;
}

/** Values are integer cents. Count grouped item totals once and treat unallocated spend as zero-plan spend. */
export function budgetPeriodHealth(items: readonly BudgetItem[]) {
  let planned = 0;
  let spent = 0;
  let overspend = 0;
  let underspend = 0;
  let hasPlan = false;
  const over: BudgetHealthImpact[] = [];
  const under: BudgetHealthImpact[] = [];

  for (const item of items) {
    if (item.isComponent) continue;
    const unallocated = isUnallocated(item);
    if (item.isSystemGenerated && !unallocated) continue;
    if (!Number.isFinite(item.spentAmount) || (!unallocated && !Number.isFinite(item.amount))) continue;
    const actual = Math.round(item.spentAmount * 100);
    const target = unallocated ? 0 : Math.round(item.amount * 100);
    const variance = actual - target;
    planned += target;
    spent += actual;
    hasPlan ||= !unallocated;
    if (!variance) continue;
    const entry = { id: item.id, name: item.name, icon: item.icon, actual, planned: target, variance, unallocated };
    if (variance > 0) {
      over.push(entry);
      overspend += variance;
    } else {
      under.push(entry);
      underspend -= variance;
    }
  }

  const net = overspend - underspend;
  return {
    hasData: hasPlan || spent !== 0,
    planned, spent, overspend, underspend, net,
    percent: planned > 0 ? 100 * Math.abs(net) / planned : null,
    offsetPercent: overspend > 0 ? 100 * Math.min(overspend, underspend) / overspend : null,
    impact: { over: over.sort(compareImpact), under: under.sort(compareImpact) },
  };
}

export type BudgetPeriodHealth = ReturnType<typeof budgetPeriodHealth>;
