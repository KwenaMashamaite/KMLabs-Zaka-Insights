import { useCallback, useEffect, useState } from 'react';
import { Budget } from '../models/Budget';
import { CreateBudgetRequest } from '../models/CreateBudgetRequest';
import { UpdateBudgetRequest } from '../models/UpdateBudgetRequest';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatInputDate, monthInputDate } from './budgetFormatting';

export interface BudgetPeriodViewModel {
  amount: string;
  error: string | null;
  fromMonth: string;
  isLoadingProposal: boolean;
  isSaving: boolean;
  isConfirmationVisible: boolean;
  payDay: string;
  toMonth: string;
  canSave: boolean;
  closeConfirmation: () => void;
  continueToConfirmation: () => boolean;
  save: () => Promise<Budget[] | null>;
  setAmount: (value: string) => void;
  setFromMonth: (value: string) => void;
  setPayDay: (value: string) => void;
  setToMonth: (value: string) => void;
}

export function useBudgetPeriodViewModel(client: IBudgetsApiClient, initialBudget?: Budget, existingBudgets: Budget[] = []): BudgetPeriodViewModel {
  const [amount, setAmount] = useState(initialBudget ? String(initialBudget.amount) : '');
  const [payDay, setPayDay] = useState(initialBudget ? String(initialBudget.payDay) : '');
  const [fromMonth, setFromMonth] = useState(initialBudget ? monthInputDate(initialBudget.fromMonth) : '');
  const [toMonth, setToMonth] = useState(initialBudget ? monthInputDate(initialBudget.toMonth) : '');
  const [isLoadingProposal, setIsLoadingProposal] = useState(!initialBudget);
  const [isSaving, setIsSaving] = useState(false);
  const [isConfirmationVisible, setIsConfirmationVisible] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (initialBudget) {
      return;
    }

    const controller = new AbortController();
    const nextMonth = nextUncoveredMonth(existingBudgets);
    setFromMonth(formatInputDate(nextMonth));
    setToMonth(formatInputDate(nextMonth));
    setIsLoadingProposal(true);
    void client.getBudgetPeriodProposal(formatInputDate(nextMonth), controller.signal)
      .then((proposal) => {
        setAmount(String(proposal.salaryIncome));
        const month = monthInputDate(proposal.budgetMonth);
        setFromMonth(month);
        setToMonth(month);
      })
      .catch((requestError: unknown) => {
        if (requestError instanceof Error && requestError.name === 'AbortError') {
          return;
        }
        setError(requestError instanceof Error ? requestError.message : 'The budget period proposal could not be loaded.');
      })
      .finally(() => setIsLoadingProposal(false));
    return () => controller.abort();
  }, [client, existingBudgets, initialBudget]);

  const canSave = !isLoadingProposal && !isSaving && (Number(amount) || 0) > 0 && Number(payDay) >= 1 && Number(payDay) <= 31 && Boolean(fromMonth) && Boolean(toMonth);

  const continueToConfirmation = useCallback(() => {
    if (!canSave) {
      setError('Enter a positive budget amount, a pay day from 1 to 31, and the budget months.');
      return false;
    }
    if (initialBudget) {
      return true;
    }
    setError(null);
    setIsConfirmationVisible(true);
    return false;
  }, [canSave, initialBudget]);

  const save = useCallback(async () => {
    if (!canSave) {
      setError('Enter a positive budget amount, a pay day from 1 to 31, and the budget months.');
      return null;
    }

    const controller = new AbortController();
    setIsSaving(true);
    setError(null);
    const request: CreateBudgetRequest = {
      amount: Number(amount),
      confirmed: true,
      fromMonth,
      payDay: Number(payDay),
      toMonth,
    };

    try {
      if (initialBudget) {
        const update: UpdateBudgetRequest = { amount: request.amount, fromMonth, payDay: request.payDay, toMonth };
        return await client.updateBudget(initialBudget.id, update, controller.signal);
      }
      return await client.createBudget(request, controller.signal);
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'The budget period could not be saved.');
      return null;
    } finally {
      setIsSaving(false);
      setIsConfirmationVisible(false);
    }
  }, [amount, canSave, client, fromMonth, initialBudget, payDay, toMonth]);

  return {
    amount,
    canSave,
    closeConfirmation: () => setIsConfirmationVisible(false),
    continueToConfirmation,
    error,
    fromMonth,
    isConfirmationVisible,
    isLoadingProposal,
    isSaving,
    payDay,
    save,
    setAmount,
    setFromMonth,
    setPayDay,
    setToMonth,
    toMonth,
  };
}

function nextUncoveredMonth(budgets: Budget[]): Date {
  const now = new Date();
  let month = new Date(now.getFullYear(), now.getMonth() + 1, 1);
  while (budgets.some((budget) => new Date(budget.fromMonth) <= month && month <= new Date(budget.toMonth))) {
    month = new Date(month.getFullYear(), month.getMonth() + 1, 1);
  }
  return month;
}
