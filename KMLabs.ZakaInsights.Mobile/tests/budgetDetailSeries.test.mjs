import assert from 'node:assert/strict';
import test from 'node:test';
import { budgetTransactionGroup, budgetTransactionLedgerFilter, summarizeBudgetTransactions } from '../src/features/budgets/viewmodels/budgetDetailSeries.ts';

const transactions = [
  { provider: 'Capitec', accountNumber: 'test-account', date: '2027-01-29T00:00:00Z', amount: -28, name: 'Supermarkets', description: 'Store A', category: 'Groceries', isMoneyIn: false },
  { provider: 'Discovery', date: '2027-01-29', amount: -12, name: 'Supermarkets', description: 'Store B', category: 'Groceries', isMoneyIn: false },
  { provider: 'Capitec', date: '2027-02-04', amount: 30, category: 'Refunds', description: 'Refund', isMoneyIn: true },
];

test('daily points and breakdown keep the original absolute spend totals and matching groups', () => {
  const { points, breakdown, total, count } = summarizeBudgetTransactions(transactions);
  assert.deepEqual(points, [{ date: '2027-01-29', amount: 40 }, { date: '2027-02-04', amount: 30 }]);
  assert.deepEqual(breakdown, [{ name: 'Supermarkets', amount: 40, transactionCount: 2 }, { name: 'Refunds', amount: 30, transactionCount: 1 }]);
  assert.equal(total, 70);
  assert.equal(count, 3);
  assert.equal(budgetTransactionGroup({ name: ' ', category: ' ' }), 'Uncategorised');
});

test('daily composition filters the same matching transactions without modifying the complete result', () => {
  assert.deepEqual(summarizeBudgetTransactions(transactions, 'Refunds').points, [{ date: '2027-02-04', amount: 30 }]);
  assert.equal(summarizeBudgetTransactions(transactions, 'Missing group').count, 0);
  assert.equal(summarizeBudgetTransactions(transactions).count, 3);
});

test('the transaction link scopes the actual ledger search by provider, account, date, description and direction', () => {
  const filter = budgetTransactionLedgerFilter(transactions[0]);
  assert.deepEqual(filter.providers, ['Capitec']);
  assert.deepEqual(filter.accountSelections, [{ provider: 'Capitec', accountNumber: 'test-account' }]);
  assert.equal(filter.fromDate, '2027-01-29');
  assert.equal(filter.toDate, '2027-01-29');
  assert.equal(filter.month, '2027-01');
  assert.equal(filter.description, 'Store A');
  assert.equal(filter.flow, 'MoneyOut');
  assert.equal(budgetTransactionLedgerFilter(transactions[2]).flow, 'MoneyIn');
  assert.equal(budgetTransactionLedgerFilter({ ...transactions[0], date: 'unknown' }), undefined);
});
