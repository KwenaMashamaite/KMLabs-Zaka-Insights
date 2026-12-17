import assert from 'node:assert/strict';
import test from 'node:test';
import {
  createTransactionFilter, searchTransactionCategories, transactionCategoryOptions, transactionCategoryQueries,
} from '../src/features/transactions/viewmodels/transactionFormatting.ts';

const accounts = [
  { provider: 'A', accountNumber: '1' },
  { provider: 'A', accountNumber: '2' },
  { provider: 'B', accountNumber: '1' },
];

test('category queries follow exact selected accounts, banks, and date scope without filtering by category', () => {
  const base = createTransactionFilter('2026-11');
  const draft = { ...base, category: 'Rent', description: 'house', providers: ['A'],
    fromDate: '2026-11-08', toDate: '2026-11-20', accountNumbers: ['1'],
    accountSelections: [{ provider: 'A', accountNumber: '1' }] };
  const queries = transactionCategoryQueries(accounts, draft);
  assert.deepEqual(queries.map(({ provider, filter }) => [provider, filter.accountNumbers]), [['A', ['1']]]);
  assert.equal(queries[0].filter.fromDate, '2026-11-08T00:00:00.000Z');
  assert.equal(queries[0].filter.toDate, '2026-11-20T23:59:59.999Z');
  assert.equal(queries[0].filter.category, null);
  assert.equal(queries[0].filter.description, null);
  const both = transactionCategoryQueries(accounts, {
    ...base, accountNumbers: ['1'], accountSelections: [{ provider: 'A', accountNumber: '1' }, { provider: 'B', accountNumber: '1' }],
  });
  assert.deepEqual(both.map(({ provider, filter }) => [provider, filter.accountNumbers]), [['A', ['1']], ['B', ['1']]]);
  assert.deepEqual(transactionCategoryQueries(accounts, { ...base, providers: ['A'] })[0].filter.accountNumbers, ['1', '2']);
  assert.deepEqual(transactionCategoryQueries([], base), []);
});

test('category choices combine real rows and summary names and search case-insensitively', () => {
  const actual = transactionCategoryOptions(
    [{ category: ' Food ' }, { category: '' }, { category: 'Transport' }],
    [{ items: [{ name: 'food' }, { name: 'Rent' }] }],
  );
  assert.deepEqual(actual, ['food', 'Rent', 'Transport']);
  assert.deepEqual(searchTransactionCategories(actual, '  EXAMPLE '), []);
  assert.deepEqual(searchTransactionCategories(actual, 'O'), ['food', 'Transport']);
  assert.deepEqual(searchTransactionCategories(actual, ''), actual);
});
