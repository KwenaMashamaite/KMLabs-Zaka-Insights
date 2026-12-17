import assert from 'node:assert/strict';
import test from 'node:test';
import { readFileSync } from 'node:fs';
import { canChangeBudgetItem, canFinalizeBudget } from '../src/features/budgets/viewmodels/budgetMutationRules.ts';

const budget = { id: 2, month: '2027-01-01', isCommitted: true, isFinalized: false, periodEndDate: '2027-01-24T00:00:00Z' };
test('finalization is limited to committed periods that ended before the current day', () => {
  assert.equal(canFinalizeBudget(budget, new Date(2027, 0, 24, 23, 59)), false);
  assert.equal(canFinalizeBudget(budget, new Date(2027, 0, 25)), true);
  assert.equal(canFinalizeBudget({ ...budget, isCommitted: false }, new Date(2027, 0, 25)), false);
  assert.equal(canFinalizeBudget({ ...budget, isFinalized: true }, new Date(2027, 0, 25)), false);
});
test('read-only and off-period items cannot be edited or removed', () => {
  const item = { budgetId: 2, budgetMonth: '2027-01-01T00:00:00Z', isSystemGenerated: false };
  assert.equal(canChangeBudgetItem(budget, item), true);
  assert.equal(canChangeBudgetItem({ ...budget, isFinalized: true }, item), false);
  assert.equal(canChangeBudgetItem(budget, { ...item, isSystemGenerated: true }), false);
  assert.equal(canChangeBudgetItem(budget, { ...item, budgetId: 3 }), false);
  assert.equal(canChangeBudgetItem(budget, { ...item, budgetMonth: '2026-12-01' }), false);
});

test('finalized-period status stays on Budgets rather than the item overview', () => {
  const read = (file) => readFileSync(new URL('../src/features/budgets/presentation/' + file, import.meta.url), 'utf8');
  const main = read('BudgetsOverviewView.tsx');
  const item = read('BudgetItemDetailView.tsx');
  assert.match(main, /onCreate=\{model\.workspaceView === 'budgets' \? addPeriod : undefined\}/);
  assert.match(read('components/BudgetPeriodCard.tsx'), /onCreate && budget\.isFinalized \?[\s\S]*?<Pill compact icon="lock" label="Finalised"/);
  assert.doesNotMatch(item, /Finalized budget|Budget item changes are unavailable/);
  assert.match(item, /item\.isSystemGenerated \? \(\s*<FeedbackNotice title="Managed by ZakaInsights"/);
  assert.match(item, /action=\{model\.editable \? <ActionButton label="Actions"/);
  assert.match(item, /visible=\{deleteVisible && model\.editable\}/);
});
