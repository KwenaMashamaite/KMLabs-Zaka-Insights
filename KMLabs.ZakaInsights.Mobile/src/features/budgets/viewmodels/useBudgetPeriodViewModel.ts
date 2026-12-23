import type { BudgetPeriodOption } from '../models/BudgetPeriodOption';
import { errorMessageOf } from '../../../shared/errors/errors';
import { useCallback, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import type { RecurringBudgetItemProposal } from '../models/BudgetPeriodProposal';
import { Budget } from '../models/Budget';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { evaluateRecurringItems, recurringItemDraft, type RecurringItemDraft, canonicalBudgetMonth, isBudgetPeriodReadOnly, nextUncoveredBudgetMonth, parseBudgetPeriodAmount, validateBudgetPeriod } from './budgetPeriodRules';

export function useBudgetPeriodViewModel(client: IBudgetsApiClient, existingBudgets: BudgetPeriodOption[], initialBudget?: Budget) {
  const [amountDraft, setAmount] = useState<string | null>(initialBudget ? String(initialBudget.amount) : null);
  const [payDay, setPayDay] = useState(initialBudget ? String(initialBudget.payDay) : '');
  const [fromMonth, setFrom] = useState(() => initialBudget ? canonicalBudgetMonth(initialBudget.fromMonth) : nextUncoveredBudgetMonth(existingBudgets));
  const [toMonthDraft, setToMonth] = useState(() => initialBudget ? canonicalBudgetMonth(initialBudget.toMonth) : '');
  const [recurringDrafts, setRecurringDrafts] = useState<Record<number, RecurringItemDraft>>({});
  const [isSaving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const saving = useRef(false);
  const toMonth = initialBudget ? toMonthDraft : fromMonth;
  const readOnly = initialBudget ? isBudgetPeriodReadOnly(initialBudget) : false;
  const loadProposal = useCallback((signal: AbortSignal) => initialBudget ? Promise.resolve(null) : client.getBudgetPeriodProposal(fromMonth, signal),
    [client, fromMonth, initialBudget]);
  const proposal = useLoadBoundary(`budget-period-proposal:${initialBudget?.id ?? 'new'}:${fromMonth}`, loadProposal);
  const salaryIncome = proposal.data?.salaryIncome;
  const suggestedAmount = typeof salaryIncome === 'number' && salaryIncome > 0 ? salaryIncome : undefined;
  const amount = amountDraft ?? (suggestedAmount === undefined ? '' : suggestedAmount.toFixed(2));
  const validation = validateBudgetPeriod(amount, payDay, fromMonth, toMonth, existingBudgets, initialBudget);
  const recurringItems = initialBudget ? [] : proposal.data?.recurringItems ?? [];
  const recurring = evaluateRecurringItems(recurringItems, recurringDrafts, parseBudgetPeriodAmount(amount));
  const canSave = !readOnly && !isSaving && (!!initialBudget || !!proposal.data) && !Object.values(validation).some(Boolean) && !recurring.error;

  function setFromMonth(value: string) {
    setError(null);
    if (!initialBudget && value !== fromMonth) { setAmount(null); setRecurringDrafts({}); }
    setFrom(value);
  }

  function updateRecurringItem(item: RecurringBudgetItemProposal, update: Partial<RecurringItemDraft>) {
    setRecurringDrafts(previous => ({ ...previous, [item.id]: { ...recurringItemDraft(item, previous), ...update } }));
  }

  async function save(confirmed: boolean): Promise<Budget | null> {
    if (!canSave || saving.current || (!initialBudget && !confirmed)) return null;

    saving.current = true;
    setSaving(true);
    setError(null);
    const draft = { amount: parseBudgetPeriodAmount(amount), payDay: Number(payDay), fromMonth, toMonth };
    const signal = new AbortController().signal;
    try {
      const result = initialBudget ? await client.updateBudget(initialBudget.id, draft, signal)
        : await client.createBudget({ ...draft, confirmed, recurringItems: proposal.data?.recurringItems ? recurring.selection : undefined }, signal);
      const saved = result.find((budget) => canonicalBudgetMonth(budget.month) === fromMonth
        && (initialBudget ? budget.id === initialBudget.id : budget.isCommitted));
      if (!saved) setError('The server didn’t return the saved period. Return to Budgets and refresh before retrying.');
      return saved ?? null;
    } catch (failure) {
      const message = failure instanceof Error ? failure.message.toLowerCase() : '';
      setError(message.includes('already set') ? 'An existing budget overlaps these months. Choose another month.'
        : message.includes('no longer be changed') || message.includes('finalized') ? 'This budget is now read-only.'
        : errorMessageOf(failure, 'Couldn’t save the budget period. Try again.'));
      return null;
    } finally {
      saving.current = false;
      setSaving(false);
    }
  }

  return { recurringItems, recurring, recurringDrafts, updateRecurringItem, amount, suggestedAmount, payDay, fromMonth, toMonth, proposal, validation, canSave, readOnly, error, isSaving, save, setAmount, setPayDay, setFromMonth, setToMonth };
}
