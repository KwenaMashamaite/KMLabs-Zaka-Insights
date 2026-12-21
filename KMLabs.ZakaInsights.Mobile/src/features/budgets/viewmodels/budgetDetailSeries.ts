import type { BudgetDailySpendPoint } from '../models/BudgetDailySpendPoint';
import type { BudgetItemBreakdownEntry } from '../models/BudgetItemBreakdownEntry';
import type { BudgetTransaction } from '../models/BudgetTransaction';

export function budgetTransactionGroup(transaction: BudgetTransaction): string {
  return transaction.name?.trim() || transaction.category?.trim() || 'Uncategorised';
}

export function summarizeBudgetTransactions(transactions: BudgetTransaction[], group?: string) {
  const daily = new Map<string, BudgetDailySpendPoint>();
  const breakdown = new Map<string, BudgetItemBreakdownEntry>();
  let total = 0;
  let count = 0;
  for (const transaction of transactions) {
    const name = budgetTransactionGroup(transaction);
    if (group && name !== group) continue;

    const amount = Math.abs(transaction.amount);
    const previous = breakdown.get(name) ?? { name, amount: 0, transactionCount: 0 };
    breakdown.set(name, { name, amount: previous.amount + amount, transactionCount: previous.transactionCount + 1 });
    total += amount;
    count += 1;
    const date = new Date(transaction.date);
    if (Number.isFinite(date.getTime())) {
      const key = date.toISOString().slice(0, 10);
      const point = daily.get(key) ?? { date: key, amount: 0, transactionCount: 0 };
      daily.set(key, { ...point, amount: point.amount + amount, transactionCount: point.transactionCount + 1 });
    }
  }
  const points = [...daily.values()].sort((a, b) => a.date.localeCompare(b.date));
  return { points, breakdown: [...breakdown.values()].sort((a, b) => b.amount - a.amount), total, count };
}
