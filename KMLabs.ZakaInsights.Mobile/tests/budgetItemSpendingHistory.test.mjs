import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { budgetItemSpendingHistory, historyBudgetVariance } from '../src/features/budgets/viewmodels/recurringBudgetHistory.ts';

const item = (month, id, spentAmount, amount, other = {}) => ({
  budgetMonth: month + '-01', budgetId: id, id, name: 'Car Ownership', isRecurring: true,
  isComponent: false, spentAmount, amount, ...other,
});
const current = item('2026-12', 12, 800, 400);

test('shows only prior matching recurring budgets and orders chart and list separately', () => {
  const oct = item('2026-10', 10, 50, 100);
  const sep = item('2026-09', 9, 200.25, 100);
  const data = budgetItemSpendingHistory([oct, sep, oct, current, item('2027-01', 13, 5000, 1),
    item('2026-11', 11, 99, 100, { name: 'Car insurance' }),
    item('2026-11', 14, 99, 100, { isRecurring: false }),
    item('2026-11', 15, 99, 100, { isComponent: true })], current, '2026-12-01');
  assert.deepEqual(data.rows.map(r => r.month), ['2026-10', '2026-09']);
  assert.deepEqual(data.chronological.map(r => r.month), ['2026-09', '2026-10']);
  assert.deepEqual(data.rows[0].items, [oct]);
  assert.equal(data.totalSpent, 250.25);
  assert.equal(data.averageSpent, 125.13);
  assert.equal(data.variance, 50.25);
  assert.equal(data.peak.month, '2026-09');
  assert.equal(data.trend.change, -150.25);
});

test('first budget has no statistics or fabricated comparison', () => {
  const history = budgetItemSpendingHistory([current], current, '2026-12');
  assert.deepEqual(history.rows, []);
  assert.equal(history.averageSpent, 0);
  assert.equal(history.peak, undefined);
  assert.equal(history.trend, undefined);
});

test('zero spend can have a later increase without a false percentage or infinity', () => {
  const history = budgetItemSpendingHistory([item('2026-10', 10, 0, 1), item('2026-11', 11, 2.01, 1)], current, '2026-12');
  assert.equal(history.trend.change, 2.01);
  assert.equal(history.trend.percent, undefined);
  assert.equal(history.peak.share, 100);
  assert.equal(history.variance, 0.01);
});

test('reports mixed variances and ignores misleading peak shares when refunds make a period negative', () => {
  const history = budgetItemSpendingHistory([item('2026-10', 10, -1, 1), item('2026-11', 11, 2.12, 1)], current, '2026-12');
  assert.equal(history.peak, undefined);
  assert.equal(historyBudgetVariance(history.rows[0]), 1.12);
  assert.equal(historyBudgetVariance(history.rows[1]), -2);
  assert.equal(historyBudgetVariance({ spent: 0.1 + 0.2, budgeted: 0.3 }), 0);
});

test('history keeps list and chart modes, in-card budget details, refresh and open-period navigation', () => {
  const source = readFileSync(new URL('../src/features/budgets/presentation/BudgetRecurringHistoryView.tsx', import.meta.url), 'utf8');
  for (const label of ['List', 'Charts', 'Bars', 'Trend', 'Compare', 'No previous budgets yet', 'Average per budget']) assert.ok(source.includes(label));
  assert.match(source, /<Panel style=\{styles.stack\}>[\s\S]*<BudgetHistoryPlot[\s\S]*<ChartValuesDisclosure title="Budget details"/);
  assert.match(source, /getBudgetPeriod\(periodId, historicalMonth, signal\)/);
  assert.match(source, /navigation.push\('BudgetItemDetail'/);
  assert.match(source, /useLoadRefreshControl\(state.activity, refresh\)/);
});

test('history places its chart-type switch beside its plot in a tightly spaced group', () => {
  const source = readFileSync(new URL('../src/features/budgets/presentation/BudgetRecurringHistoryView.tsx', import.meta.url), 'utf8');
  assert.match(source, /<View style=\{styles.chartGroup\}>\s*<BudgetChartSwitch[\s\S]*?<BudgetHistoryPlot[\s\S]*?<\/View>/);
  assert.match(source, /chartGroup: \{ gap: spacing.xs \}/);
  assert.match(source, /<PanelTabs<'list' \| 'charts'> label="Spending history view" level="nested"/);
});
