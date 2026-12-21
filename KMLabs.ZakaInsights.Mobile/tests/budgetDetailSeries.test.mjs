import assert from 'node:assert/strict';
import test from 'node:test';
import { budgetTransactionGroup, summarizeBudgetTransactions } from '../src/features/budgets/viewmodels/budgetDetailSeries.ts';

import { budgetDailyTimeline, itemBudgetStatus } from '../src/features/budgets/viewmodels/budgetItemOverviewPresentation.ts';

const transactions = [
  { provider: 'Capitec', accountNumber: 'test-account', date: '2027-01-29T00:00:00Z', amount: -28, name: 'Supermarkets', description: 'Store A', category: 'Groceries', isMoneyIn: false },
  { provider: 'Discovery', date: '2027-01-29', amount: -12, name: 'Supermarkets', description: 'Store B', category: 'Groceries', isMoneyIn: false },
  { provider: 'Capitec', date: '2027-02-04', amount: 30, category: 'Refunds', description: 'Refund', isMoneyIn: true },
];

test('daily points and breakdown keep the original absolute spend totals and matching groups', () => {
  const { points, breakdown, total, count } = summarizeBudgetTransactions(transactions);
  assert.deepEqual(points, [{ date: '2027-01-29', amount: 40, transactionCount: 2 }, { date: '2027-02-04', amount: 30, transactionCount: 1 }]);
  assert.deepEqual(breakdown, [{ name: 'Supermarkets', amount: 40, transactionCount: 2 }, { name: 'Refunds', amount: 30, transactionCount: 1 }]);
  assert.equal(total, 70);
  assert.equal(count, 3);
  assert.equal(budgetTransactionGroup({ name: ' ', category: ' ' }), 'Uncategorised');
});

test('daily composition filters the same matching transactions without modifying the complete result', () => {
  assert.deepEqual(summarizeBudgetTransactions(transactions, 'Refunds').points, [{ date: '2027-02-04', amount: 30, transactionCount: 1 }]);
  assert.equal(summarizeBudgetTransactions(transactions, 'Missing group').count, 0);
  assert.equal(summarizeBudgetTransactions(transactions).count, 3);
});

test('the spending card separates the budget limit from overspend and preserves minimum and zero target behavior', () => {
  assert.deepEqual(itemBudgetStatus(2016.08, 1000, false), {
    percent: 201.608, difference: 1016.08, state: 'over', stop: 100000 / 201608 * 100,
  });
  assert.equal(itemBudgetStatus(2016.08, 2500, false).difference, 483.92);
  assert.equal(itemBudgetStatus(2016.08, 2500, false).state, 'left');
  assert.equal(itemBudgetStatus(15, 20, true).state, 'short');
  assert.equal(itemBudgetStatus(26, 20, true).state, 'met');
  assert.equal(itemBudgetStatus(0.1 + 0.2, 0.3, false).state, 'at');
  assert.equal(itemBudgetStatus(25, 0, false).percent, undefined);
  assert.equal(itemBudgetStatus(25, 0, false).stop, 0);
});

test('daily plots span the configured period, pad only the line with zero days, and retain actual table rows', () => {
  const points = summarizeBudgetTransactions(transactions).points;
  const timeline = budgetDailyTimeline(points, '2027-01-25', '2027-02-24');
  assert.equal(timeline.slots, 31);
  assert.deepEqual(timeline.days.map(({ position, ...row }) => row), points);
  assert.equal(timeline.dateAt(timeline.line[0].position), '2027-01-25');
  assert.equal(timeline.line[0].amount, 0);
  assert.equal(timeline.line.find(({ position }) => timeline.dateAt(position) === '2027-01-29').amount, 40);
  assert.equal(timeline.dateAt(timeline.line.at(-1).position), '2027-02-24');
  assert.equal(timeline.line.at(-1).amount, 0);
  assert.equal(budgetDailyTimeline([], '2027-01-25', '2027-02-24'), undefined);
});
