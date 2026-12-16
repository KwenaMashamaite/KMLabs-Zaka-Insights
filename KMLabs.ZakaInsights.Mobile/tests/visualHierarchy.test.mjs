import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import { budgetItemCardPresentation } from '../src/features/budgets/viewmodels/budgetItemCardPresentation.ts';
import { footerMinimumWidth } from '../src/shared/components/sheetFooterLayout.ts';

const budget = { amount: 200, spentAmount: 480.5, isMinimumAmount: false, isSystemGenerated: false };

test('budget cards show true remaining, over-limit and minimum-target values', () => {
  assert.deepEqual(budgetItemCardPresentation(budget), {
    status: 'Over limit', differenceLabel: 'Over by', difference: 280.5, progress: 100, tone: 'error',
  });
  assert.deepEqual(budgetItemCardPresentation({ ...budget, spentAmount: 100 }), {
    status: 'Within limit', differenceLabel: 'Remaining', difference: 100, progress: 50, tone: 'success',
  });
  assert.equal(budgetItemCardPresentation({ ...budget, spentAmount: 100, isMinimumAmount: true }).status, 'Below minimum');
  assert.equal(budgetItemCardPresentation({ ...budget, isMinimumAmount: true }).differenceLabel, 'Above minimum');
  assert.equal(budgetItemCardPresentation({ ...budget, amount: 0 }).progress, null);
  assert.equal(budgetItemCardPresentation({ ...budget, amount: Number.NaN }), null);
  assert.equal(budgetItemCardPresentation({ ...budget, isSystemGenerated: true }), null);
});

test('footer width follows whole words, not total label length, and scales with accessibility text sizes', () => {
  assert.equal(footerMinimumWidth('Save changes', 15, 1, 16), footerMinimumWidth('changes', 15, 1, 16));
  assert.ok(footerMinimumWidth('Continue', 15, 2, 16) > footerMinimumWidth('Continue', 15, 1, 16));
  assert.equal(footerMinimumWidth('Done', 15, 1, 16, 26) - footerMinimumWidth('Done', 15, 1, 16), 26);
});

test('budget composition keeps a nested chart selector and a shared footer with proper selection affordances', async () => {
  const chart = await readFile(new URL('../src/features/budgets/presentation/components/BudgetDailySpendView.tsx', import.meta.url), 'utf8');
  const choice = await readFile(new URL('../src/features/budgets/presentation/components/BudgetChoiceSheet.tsx', import.meta.url), 'utf8');
  assert.match(chart, /<SegmentedTabs level="nested"[\s\S]*?<SelectField label="Composition"/);
  assert.match(choice, /footer=\{<SheetActionFooter>/);
  assert.match(choice, /<SelectablePanel[\s\S]+selected=\{draft === value\}/);
});
