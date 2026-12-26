import assert from 'node:assert/strict';
import test from 'node:test';
import { evaluateRecurringItems } from '../src/features/budgets/viewmodels/budgetPeriodRules.ts';

const items = [
  { id: 1, name: 'Food', amount: 100.10 },
  { id: 2, name: 'Groceries', amount: 60, parentItemId: 1 },
  { id: 3, name: 'Transport', amount: 50.20 },
];

test('included components do not double count; excluded or unlinked items count independently', () => {
  const result = evaluateRecurringItems(items, {}, 150.30);
  assert.equal(result.total, 150.30);
  assert.equal(result.error, null);
  assert.equal(evaluateRecurringItems(items, {}, 150.29).error !== null, true);
});

test('users may deselect or adjust recurring allocations before saving', () => {
  const result = evaluateRecurringItems(items, { 1: { selected: false, amount: '100.10' }, 3: { selected: true, amount: '35.00' } }, 95);
  assert.equal(result.total, 95);
  assert.equal(result.error, null);
  assert.deepEqual(result.selection, [{ id: 2, amount: 60 }, { id: 3, amount: 35 }]);
});

test('selected child cannot exceed its selected parent; invalid amounts cannot save', () => {
  assert.match(evaluateRecurringItems(items, { 1: { selected: true, amount: '40' } }, 200).error, /parent/);
  assert.match(evaluateRecurringItems(items, { 1: { selected: true, amount: '0' } }, 200).error, /positive/);
  assert.match(evaluateRecurringItems(items, { 1: { selected: true, amount: '3.333' } }, 200).error, /positive/);
});

test('an explicit empty selection is valid', () => {
  const drafts = Object.fromEntries(items.map(item => [item.id, { selected: false, amount: '100' }]));
  assert.deepEqual(evaluateRecurringItems(items, drafts, 1), { total: 0, error: null, selection: [] });
});
