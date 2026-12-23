import type { RecurringBudgetItemProposal } from '../models/BudgetPeriodProposal';
import type { BudgetPeriodOption } from '../models/BudgetPeriodOption';
import type { Budget } from '../models/Budget';

export function budgetMonthValue(year: number, month: number): string {
  return `${String(year).padStart(4, '0')}-${String(month).padStart(2, '0')}-01`;
}

export function canonicalBudgetMonth(value: string): string {
  return value.slice(0, 7) + '-01';
}

export function periodsOverlap(budgets: BudgetPeriodOption[], from: string, until: string, exceptId?: number): boolean {
  return budgets.some((budget) => budget.id !== exceptId &&
    canonicalBudgetMonth(budget.fromMonth) <= until && canonicalBudgetMonth(budget.toMonth) >= from);
}

export function nextUncoveredBudgetMonth(budgets: BudgetPeriodOption[], today = new Date()): string {
  let year = today.getFullYear();
  let month = today.getMonth() + 2;
  if (month === 13) { year += 1; month = 1; }
  let key = budgetMonthValue(year, month);
  while (periodsOverlap(budgets, key, key)) {
    month += 1;
    if (month === 13) { year += 1; month = 1; }
    key = budgetMonthValue(year, month);
  }
  return key;
}

export function isBudgetPeriodReadOnly(budget: Budget): boolean {
  return budget.isCommitted || budget.isFinalized || budget.budgetItemCount > 0;
}

export function parseBudgetPeriodAmount(text: string): number {
  const value = text.trim();
  if (!/^(?:\d+(?:[.,]\d{0,2})?|[.,]\d{1,2})$/.test(value)) return 0;
  const amount = Number(value.replace(',', '.'));
  return Number.isFinite(amount) ? amount : 0;
}

export function validateBudgetPeriod(
  amount: string, payDay: string, fromMonth: string, untilMonth: string, budgets: BudgetPeriodOption[], existing?: Budget,
) {
  const validMonth = (value: string) => /^(?!0000)\d{4}-(?:0[1-9]|1[0-2])-01$/.test(value);
  const monthsValid = validMonth(fromMonth) && validMonth(untilMonth);
  return {
    amount: parseBudgetPeriodAmount(amount) > 0 ? null : 'Enter an amount greater than zero.',
    payDay: /^\d{1,2}$/.test(payDay) && Number(payDay) >= 1 && Number(payDay) <= 31 ? null : 'Choose a day from 1 to 31.',
    months: !monthsValid ? 'Choose valid budget months.'
      : fromMonth > untilMonth ? 'The start month must not be after the end month.'
      : !existing && fromMonth !== untilMonth ? 'Create one budget period at a time.'
      : periodsOverlap(budgets, fromMonth, untilMonth, existing?.id) ? 'An existing budget overlaps these months.' : null,
  };
}

export interface RecurringItemDraft {
  selected: boolean;
  amount: string;
}

export function recurringItemDraft(item: RecurringBudgetItemProposal, drafts: Record<number, RecurringItemDraft>): RecurringItemDraft {
  return drafts[item.id] ?? { selected: true, amount: item.amount.toFixed(2) };
}

export function evaluateRecurringItems(items: RecurringBudgetItemProposal[], drafts: Record<number, RecurringItemDraft>, budgetAmount: number) {
  const selected = items.filter(item => recurringItemDraft(item, drafts).selected);
  const cents = new Map(selected.map(item => [item.id, Math.round(parseBudgetPeriodAmount(recurringItemDraft(item, drafts).amount) * 100)]));
  const total = selected.filter(item => item.parentItemId == null || !cents.has(item.parentItemId))
    .reduce((sum, item) => sum + (cents.get(item.id) ?? 0), 0);
  const invalidAmount = [...cents.values()].some(value => value <= 0 || !Number.isSafeInteger(value));
  const invalidParent = selected.some(parent => selected.filter(item => item.parentItemId === parent.id)
    .reduce((sum, item) => sum + (cents.get(item.id) ?? 0), 0) > (cents.get(parent.id) ?? 0));
  const over = total > Math.round(budgetAmount * 100);
  return {
    total: total / 100,
    error: invalidAmount ? 'Enter a positive amount for each selected recurring item.'
      : invalidParent ? 'Included items cannot exceed their parent budget item amount.'
      : over ? 'The recurring items exceed your budget. Choose fewer items or adjust their amounts.' : null,
    selection: selected.map(item => ({ id: item.id, amount: (cents.get(item.id) ?? 0) / 100 })),
  };
}
