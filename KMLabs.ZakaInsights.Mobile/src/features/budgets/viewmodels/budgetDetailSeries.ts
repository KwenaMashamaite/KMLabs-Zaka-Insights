import type { BudgetDailySpendPoint } from '../models/BudgetDailySpendPoint';
import type { BudgetItemBreakdownEntry } from '../models/BudgetItemBreakdownEntry';
import type { BudgetTransaction } from '../models/BudgetTransaction';

export function budgetTransactionGroup(transaction: BudgetTransaction): string {
  return transaction.name?.trim() || transaction.category?.trim() || 'Uncategorised';
}

export function summarizeBudgetTransactions(transactions: BudgetTransaction[], group?: string) {
  const daily = new Map<string, number>();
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
      daily.set(key, (daily.get(key) ?? 0) + amount);
    }
  }
  const points: BudgetDailySpendPoint[] = [...daily].sort(([a], [b]) => a.localeCompare(b)).map(([date, amount]) => ({ date, amount }));
  return { points, breakdown: [...breakdown.values()].sort((a, b) => b.amount - a.amount), total, count };
}
