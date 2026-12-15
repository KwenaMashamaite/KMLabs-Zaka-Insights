import type { SavingsAccount } from '../models/SavingsAccount';
import type { SavingsGoal } from '../models/SavingsGoal';
import type { SaveSavingsGoalRequest } from '../models/SaveSavingsGoalRequest';

export function eligibleGoalAccounts(accounts: SavingsAccount[]): SavingsAccount[] {
  return accounts.filter((account) => accounts.filter((item) => item.accountNumber.toLowerCase() === account.accountNumber.toLowerCase()).length === 1);
}

export function isEditableGoal(goal: SavingsGoal): boolean {
  return goal.status.toLowerCase() === 'in progress';
}

export function savingsGoalDraft(input: { name: string; amount: string; start: string; due: string }, account: SavingsAccount | undefined,
  goals: SavingsGoal[], editing?: SavingsGoal, today = new Date().toISOString().slice(0, 10)):
  { error: string } | { request: SaveSavingsGoalRequest } {
  if (!account) return { error: 'Choose an eligible savings account.' };
  if (!input.name.trim()) return { error: 'Enter a goal name.' };
  const amount = input.amount.trim().replace(',', '.');
  const targetAmount = Number(amount);
  if (!/^\d+(\.\d{1,2})?$/.test(amount) || targetAmount <= 0 || !Number.isSafeInteger(Math.round(targetAmount * 100))) {
    return { error: 'Enter a goal amount greater than zero, using up to two decimal places.' };
  }
  const year = today.slice(0, 4);
  const validMonth = (month: string) => /^\d{4}-(0[1-9]|1[0-2])$/.test(month) && month.startsWith(year + '-');
  if (!validMonth(input.start) || !validMonth(input.due)) return { error: 'Choose a start and due month in the current year.' };
  const startDate = input.start + '-01';
  const [dueYear, dueMonth] = input.due.split('-').map(Number);
  const targetDate = input.due + '-' + new Date(Date.UTC(dueYear, dueMonth, 0)).getUTCDate();
  if (startDate < today) return { error: 'The start month must begin today or later.' };
  if (startDate > targetDate) return { error: 'The start month can’t be after the due month.' };
  if (editing && (!isEditableGoal(editing) || targetAmount < editing.savedAmount
    || Math.round(targetAmount * 100) < editing.targets.reduce((sum, item) => sum + Math.round(item.targetAmount * 100), 0))) {
    return { error: 'Only in-progress goals can be edited, and the amount must cover savings and existing targets.' };
  }
  if (goals.some((item) => item.id !== editing?.id && isEditableGoal(item)
    && item.accountNumber.toLowerCase() === account.accountNumber.toLowerCase()
    && item.startDate.slice(0, 10) <= targetDate && item.targetDate.slice(0, 10) >= startDate)) {
    return { error: 'Another in-progress goal overlaps these months on this account.' };
  }
  return { request: { name: input.name.trim(), targetAmount, startDate, targetDate } };
}
