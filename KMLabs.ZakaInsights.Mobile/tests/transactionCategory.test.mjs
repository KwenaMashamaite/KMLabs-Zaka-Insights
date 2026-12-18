import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import {
  filterProviderCategories, hasTransactionCategoryChanges, providerCategoryOptions, revertTransactionCategory, saveTransactionCategory,
  selectedProviderCategory,
} from '../src/features/transactions/viewmodels/transactionCategoryOperations.ts';

const source = await readFile(new URL('../src/features/transactions/services/TransactionsApiClient.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText.replace("'../../../shared/http/ApiHttpError'", JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href));
const { TransactionsApiClient } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));

const transaction = {
  provider: 'Bank A/1', id: 17, accountNumber: '12345678', date: '2026-11-18T10:00:00Z',
  description: 'MARKET', originalDescription: 'MARKET', category: 'Groceries', originalCategory: 'Groceries',
  categoryOverride: null, moneyOut: 125.25, fee: 2, balance: 900, isSplitParent: false, isMatchedInternalTransfer: false,
};

function response(data, status = 200) {
  return {
    ok: status === 200, status, statusText: status === 200 ? 'OK' : 'Unavailable', contentType: 'application/json',
    body: JSON.stringify({ success: status === 200, message: status === 200 ? 'Saved' : 'Unavailable', data }),
  };
}

test('the picker lists only valid, unique options for the selected provider', () => {
  const rules = [
    { provider: ' bank A/1 ', transactionTypes: ['Household', 'Groceries', '  ', 'No Category', 'household'] },
    { provider: 'Bank A/1', transactionTypes: ['Utilities', ' Groceries ', 'My custom category'] },
    { provider: 'Bank B', transactionTypes: ['Dining'] },
  ];
  const options = providerCategoryOptions('Bank A/1', rules);
  assert.deepEqual(options, ['Groceries', 'Household', 'My custom category', 'Utilities']);
  assert.equal(selectedProviderCategory('  household ', options), 'Household');
  assert.equal(selectedProviderCategory('Dining', options), undefined);
  assert.deepEqual(filterProviderCategories(options, '  HOUSE '), ['Household']);
  assert.deepEqual(filterProviderCategories(options, 'Dining'), []);
  assert.deepEqual(providerCategoryOptions('Unknown bank', rules), []);
});

for (const [matching, future] of [[false, false], [true, false], [false, true], [true, true]]) {
  test(`save sends the selected transaction and scope: matching=${matching}, future=${future}`, async () => {
    const signal = new AbortController().signal;
    const calls = [];
    const updated = { ...transaction, categoryOverride: 'Household' };
    const client = new TransactionsApiClient({ async request(...args) { calls.push(args); return response(updated); } });
    const result = await saveTransactionCategory(client, transaction, ' household ', ['Household'], matching, future, signal);
    assert.deepEqual(result, updated);
    assert.deepEqual(calls, [[
      '/api/financial-data/providers/Bank%20A%2F1/transactions/17/category-override', 'PUT',
      { category: 'Household', applyToMatchingTransactions: matching, applyToFutureTransactions: future }, signal,
    ]]);
  });
}

test('empty, sentinel and other-provider selections make no write', async () => {
  const client = { updateCategoryOverride() { assert.fail('No category override should be submitted.'); } };
  const signal = new AbortController().signal;
  for (const invalid of ['', 'No category', 'Dining']) {
    await assert.rejects(saveTransactionCategory(client, transaction, invalid, ['Household'], false, false, signal),
      /Choose a category available for this provider/);
  }
});

for (const matching of [false, true]) {
  test(`revert sends the correct record and matching scope (${matching}) and returns the provider category`, async () => {
    const signal = new AbortController().signal;
    const calls = [];
    const client = new TransactionsApiClient({ async request(...args) { calls.push(args); return response(transaction); } });
    const result = await revertTransactionCategory(client, { ...transaction, categoryOverride: 'Household' }, matching, signal);
    assert.deepEqual(result, transaction);
    assert.deepEqual(calls, [[
      `/api/financial-data/providers/Bank%20A%2F1/transactions/17/category-override?applyToMatchingTransactions=${matching}`,
      'DELETE', undefined, signal,
    ]]);
  });
}

test('a failed or incomplete category response never yields a transaction to publish', async () => {
  const signal = new AbortController().signal;
  const failed = new TransactionsApiClient({ async request() { return response(null, 503); } });
  const incomplete = new TransactionsApiClient({ async request() { return response(null); } });
  await assert.rejects(saveTransactionCategory(failed, transaction, 'Household', ['Household'], false, false, signal), /temporarily unavailable/i);
  await assert.rejects(revertTransactionCategory(incomplete, transaction, false, signal), /restored transaction was not returned/);
});

test('category save requires a choice and a change in category or matching scope', () => {
  assert.equal(hasTransactionCategoryChanges('Groceries', undefined, false, false), false);
  assert.equal(hasTransactionCategoryChanges('Groceries', undefined, true, true), false);
  assert.equal(hasTransactionCategoryChanges('Groceries', ' groceries ', false, false), false);
  assert.equal(hasTransactionCategoryChanges('Groceries', 'Internet', false, false), true);
  assert.equal(hasTransactionCategoryChanges('Groceries', 'Groceries', true, false), true);
  assert.equal(hasTransactionCategoryChanges('Groceries', 'Groceries', false, true), true);
});
