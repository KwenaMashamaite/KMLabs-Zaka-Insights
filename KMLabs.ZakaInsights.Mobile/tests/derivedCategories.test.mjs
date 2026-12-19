import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { LoadController } from '../src/shared/feedback/LoadController.ts';

const source = await readFile(new URL('../src/features/transactions/viewmodels/derivedCategoryData.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText.replace("'./transactionFormatting'", JSON.stringify(new URL('../src/features/transactions/viewmodels/transactionFormatting.ts', import.meta.url).href));
const { categoryStatementMonths, loadCategoryBreakdown, loadDerivedCategoryPeriod, summarizeCategoryBreakdown, summarizeDerivedCategories } =
  await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));

const bankA = { provider: 'Bank A', accountNumber: '0001', statementMonths: ['2026-12-01', '2026-11', '2026-13'] };
const bankB = { provider: 'Bank B', accountNumber: '0002', statementMonths: ['2026-12', '2026-10'] };
const rows = [
  { id: 1, provider: 'Bank A', category: 'Other', categoryOverride: 'Groceries', description: 'STORE', nameOverride: 'Food shop', moneyOut: -50, fee: 2 },
  { id: 2, provider: 'Bank B', category: 'Groceries', description: 'STORE', nameOverride: 'Food shop', moneyOut: -25 },
  { id: 3, provider: 'Bank A', category: 'Groceries', description: 'Refund', moneyIn: 20 },
  { id: 4, provider: 'Bank B', category: 'Fees', description: 'Fee', fee: 5 },
];

test('derived categories use effective categories and real records for the count and amounts', () => {
  assert.deepEqual(summarizeDerivedCategories(rows), [
    { name: 'Groceries', transactionCount: 3, amount: 95 },
    { name: 'Fees', transactionCount: 1, amount: 5 },
  ]);
  assert.deepEqual(summarizeDerivedCategories([]), []);
});

test('spending share groups the visible name and reported card, excluding credits and fees', () => {
  const result = summarizeCategoryBreakdown([
    { ...rows[0], cardReference: '***1234' },
    { ...rows[0], cardReference: '1234', moneyOut: -10 },
    { ...rows[0], cardReference: '***9876', moneyOut: -15 },
    { ...rows[0], cardReference: '***1234', provider: 'Bank B', moneyOut: -5 },
    rows[1], rows[2], rows[3],
  ]);
  assert.deepEqual(result.summaries.map(({ name, total }) => [name, total]), [['IN', 20], ['OUT', -105], ['FEES', 13]]);
  assert.equal(result.total, 105);
  assert.equal(new Set(result.items.map(({ key }) => key)).size, 4);
  assert.deepEqual(result.items.map(({ name, cardLabel, amount, percentage }) => [name, cardLabel, amount, percentage]), [
    ['Food shop', 'Card 1234', 60, 60 / 105],
    ['Food shop', undefined, 25, 25 / 105],
    ['Food shop', 'Card 9876', 15, 15 / 105],
    ['Food shop', 'Card 1234', 5, 5 / 105],
  ]);
  const creditOnly = summarizeCategoryBreakdown([rows[2], rows[3], { description: 'No value' }]);
  assert.equal(creditOnly.total, 0);
  assert.deepEqual(creditOnly.items, []);
});

test('only imported months are offered and a refresh does not jump to a newer statement', async () => {
  assert.deepEqual(categoryStatementMonths([bankA, bankB]), ['2026-12', '2026-11', '2026-10']);
  const calls = [];
  const signal = new AbortController().signal;
  const client = {
    async getAccounts(received) { assert.equal(received, signal); return [bankA, bankB]; },
    async queryTransactions(queries, received) { assert.equal(received, signal); calls.push(queries); return { transactions: rows }; },
  };
  const initial = await loadDerivedCategoryPeriod(client, undefined, undefined, signal);
  const prior = await loadDerivedCategoryPeriod(client, undefined, '2026-11', signal);
  const selected = await loadDerivedCategoryPeriod(client, '2026-10', '2026-11', signal);
  const invalid = await loadDerivedCategoryPeriod(client, '2027-01', '2026-11', signal);
  assert.equal(invalid.month, '2026-11');
  assert.deepEqual([initial.month, prior.month, selected.month], ['2026-12', '2026-11', '2026-10']);
  assert.deepEqual(calls[1].map(({ provider, filter }) => [provider, filter.accountNumbers, filter.category, filter.fromDate, filter.toDate]), [
    ['Bank A', ['0001'], null, '2026-11-01T00:00:00.000Z', '2026-11-30T23:59:59.999Z'],
    ['Bank B', ['0002'], null, '2026-11-01T00:00:00.000Z', '2026-11-30T23:59:59.999Z'],
  ]);
  const empty = await loadDerivedCategoryPeriod({ getAccounts: async () => [], queryTransactions: () => assert.fail('No account query expected') },
    undefined, '2026-11', signal);
  assert.deepEqual(empty, { month: '2026-11', months: [], transactions: [] });
});

test('breakdown retries the same category, month and accounts and retains the previous list on failure', async () => {
  const calls = [];
  const client = {
    getAccounts: async () => [bankA, bankB],
    async queryTransactions(queries) {
      calls.push(queries);
      if (calls.length === 2) throw new TypeError('Network request failed');
      return { transactions: rows.slice(0, 3) };
    },
  };
  const controller = new LoadController((signal) => loadCategoryBreakdown(client, 'Groceries', '2026-11', signal));
  await controller.activate();
  await controller.refresh();
  assert.deepEqual(controller.getSnapshot().data, rows.slice(0, 3));
  assert.equal(controller.getSnapshot().failure.kind, 'network');
  await controller.refresh();
  assert.equal(controller.getSnapshot().failure, null);
  assert.deepEqual(calls[0], calls[1]);
  assert.deepEqual(calls[1], calls[2]);
  for (const { filter } of calls[0]) {
    assert.equal(filter.category, 'Groceries');
    assert.equal(filter.fromDate, '2026-11-01T00:00:00.000Z');
    assert.deepEqual(filter.sort, { sortBy: 8, direction: 2 });
  }
  controller.deactivate();
});

test('malformed responses are not presented as empty categories', async () => {
  const client = { getAccounts: async () => [bankA], queryTransactions: async () => ({ transactions: null }) };
  const signal = new AbortController().signal;
  await assert.rejects(loadDerivedCategoryPeriod(client, '2026-11', undefined, signal), /incomplete/);
  await assert.rejects(loadCategoryBreakdown(client, 'Groceries', '2026-11', signal), /incomplete/);
});
