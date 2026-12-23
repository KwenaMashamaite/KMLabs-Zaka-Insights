import assert from 'node:assert/strict';
import test from 'node:test';
import { budgetAmounts, budgetSpendRows, filterBudgetItems } from '../src/features/budgets/viewmodels/budgetWorkspaceData.ts';

const rent = { id: 1, name: 'Rent', amount: 400, spentAmount: 425, transactionCount: 1, isRecurring: true };
const groceries = { id: 2, name: 'Groceries', amount: 200, spentAmount: 0, transactionCount: 0 };
const system = [
  { id: 3, name: 'Unallocated transactions', amount: 0, spentAmount: 75, transactionCount: 1, isSystemGenerated: true },
  { id: 4, name: 'Other Income', amount: 0, spentAmount: 100, isSystemGenerated: true },
];
const items = [rent, groceries, ...system];

test('allocation uses the server’s available amount and subtracts unallocated spend once', () => {
  assert.deepEqual(budgetAmounts({ amount: 1000, availableAmount: 400 }, items), { budgeted: 600, unallocated: 75, remaining: 325 });
});

test('budget search includes managed and regular items but excludes components', () => {
  assert.deepEqual(filterBudgetItems(items, ' ReCurring '), [rent]);
  assert.deepEqual(filterBudgetItems(items, 'income'), [system[1]]);
  assert.deepEqual(filterBudgetItems(items, ' system '), [system[1], system[0]]);
  assert.deepEqual(filterBudgetItems([...items, { ...rent, id: 5, isComponent: true }], ''), [rent, groceries, system[1], system[0]]);
});

test('budgeted series excludes system spending and unspent salary; actual includes unallocated spend', () => {
  assert.deepEqual(budgetSpendRows(items, 'budgeted').map(({ key, amount }) => [key, amount]),
    [['1', 400], ['2', 200]]);
  assert.deepEqual(budgetSpendRows(items, 'actual').map(({ key, amount }) => [key, amount]), [['1', 425], ['3', 75]]);
  assert.deepEqual(budgetSpendRows([], 'budgeted'), []);
});

test('expectations retain zero-spend targets but never target system-managed rows', () => {
  assert.deepEqual(budgetSpendRows(items, 'expectations').map(({ key, amount, target }) => [key, amount, target]),
    [['1', 425, 400], ['3', 75, null], ['2', 0, 200]]);
});

test('budget list keeps user items first and puts unallocated last even when searching', () => {
  const regular = { ...rent, id: 6, name: 'Unallocated travel' };
  const managed = { ...system[1], id: 7, name: 'System pool' };
  const mixed = [system[0], groceries, managed, regular, system[1], rent];
  assert.deepEqual(filterBudgetItems(mixed, ''), [groceries, regular, rent, managed, system[1], system[0]]);
  assert.deepEqual(filterBudgetItems(mixed, 'unallocated'), [regular, system[0]]);
  assert.deepEqual(filterBudgetItems(mixed, 'system'), [managed, system[1], system[0]]);
  assert.deepEqual(mixed, [system[0], groceries, managed, regular, system[1], rent]);
});

test('unallocated remains in the item list but is absent from breakdown when no transactions match', () => {
  const empty = { ...system[0], transactionCount: 0, spentAmount: 0 };
  const component = { ...rent, id: 8, isComponent: true };
  assert.ok(filterBudgetItems([empty], '').includes(empty));
  for (const mode of ['budgeted', 'actual', 'expectations']) {
    assert.ok(budgetSpendRows([rent, empty, component], mode).every(row => row.key === '1'));
  }
});
