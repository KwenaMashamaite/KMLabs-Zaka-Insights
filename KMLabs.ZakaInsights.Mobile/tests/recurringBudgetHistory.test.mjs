import assert from 'node:assert/strict';
import test from 'node:test';
import { recurringBudgetHistory } from '../src/features/budgets/viewmodels/recurringBudgetHistory.ts';

const item = { id: 5, budgetId: 10, budgetMonth: '2026-04-01', name: ' Fuel ', isRecurring: true,
  isComponent: true, parentBudgetItemName: 'Transport', amount: 100, spentAmount: 23.10 };

test('recurring history matches the exact item relationship and each month keeps its underlying IDs', () => {
  const next = { ...item, id: 7, budgetId: 12, budgetMonth: '2026-05-01', spentAmount: 38 };
  const second = { ...item, id: 6, budgetId: 11, spentAmount: 0.20 };
  const rows = recurringBudgetHistory([item, second, item, next, { ...item, id: 9, parentBudgetItemName: 'Other' },
    { ...item, id: 99, isRecurring: false }, { ...item, id: 111, isComponent: false }], { ...item, name: 'fuel' });
  assert.deepEqual(rows, [
    { month: '2026-05', spent: 38, budgeted: 100, items: [next] },
    { month: '2026-04', spent: 23.30, budgeted: 200, items: [item, second] },
  ]);
  assert.deepEqual(recurringBudgetHistory([item], { ...item, isRecurring: false }), []);
});
