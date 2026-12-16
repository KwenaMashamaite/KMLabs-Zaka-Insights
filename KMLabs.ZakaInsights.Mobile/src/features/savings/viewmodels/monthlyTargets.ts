import type { SavingsGoal } from '../models/SavingsGoal';

export interface TargetDraft {
  name: string;
  amount: string;
  month: string;
  repeat: boolean;
}

function monthEnd(month: string): string {
  if (!/^\d{4}-(0[1-9]|1[0-2])$/.test(month)) return '';
  const [year, index] = month.split('-').map(Number);
  return new Date(Date.UTC(year, index, 0)).toISOString().slice(0, 10);
}

export function goalTargetMonths(startDate: string, endDate: string) {
  const start = startDate.slice(0, 7), end = endDate.slice(0, 7);
  if (!monthEnd(start) || !monthEnd(end) || start > end) return [];
  const [year, month] = start.split('-').map(Number);
  const result: string[] = [];
  for (let offset = 0; offset < 24; offset++) {
    const entry = new Date(Date.UTC(year, month - 1 + offset, 1)).toISOString().slice(0, 7);
    if (entry > end) break;
    result.push(entry);
  }
  return result;
}

export function targetDraftResult(goal: SavingsGoal, draft: TargetDraft, editingId?: number, today = new Date().toISOString().slice(0, 10)) {
  const name = draft.name.trim();
  const goalMonths = goalTargetMonths(goal.startDate, goal.targetDate);
  const targetDate = monthEnd(draft.month);
  const text = draft.amount.trim().replace(',', '.');
  const cents = /^\d+(?:\.\d{1,2})?$/.test(text) ? Math.round(Number(text) * 100) : NaN;
  if (goal.status.toLowerCase() !== 'in progress') return { error: 'Targets are read-only when the goal isn’t in progress.' } as const;
  if (!name) return { error: 'Enter a target name.' } as const;
  if (!Number.isSafeInteger(cents) || cents <= 0) return { error: 'Enter an amount above zero with up to two decimal places.' } as const;
  if (!goalMonths.includes(draft.month) || !targetDate || targetDate < today) return { error: 'Choose a current or future month in this goal’s period.' } as const;
  const duplicateForRemainingMonths = editingId === undefined && draft.repeat;
  const months = duplicateForRemainingMonths ? goalMonths : [draft.month];
  const other = goal.targets.filter((target) => target.id !== editingId);
  if (months.some((month) => monthEnd(month) < today)) return { error: 'This goal contains a past month. Add only a single future target.' } as const;
  if (other.some((target) => months.includes(target.targetDate.slice(0, 7)))) return { error: 'A target already exists in one of the selected months.' } as const;
  if (other.reduce((sum, target) => sum + Math.round(target.targetAmount * 100), 0) + cents * months.length > Math.round(goal.targetAmount * 100)) {
    return { error: 'The target amounts together can’t exceed the goal amount.' } as const;
  }
  return { name, targetAmount: cents / 100, targetDate, duplicateForRemainingMonths } as const;
}

export type TargetWrite = Exclude<ReturnType<typeof targetDraftResult>, { readonly error: string }>;
