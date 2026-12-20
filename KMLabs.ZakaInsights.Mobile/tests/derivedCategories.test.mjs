import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { LoadController } from '../src/shared/feedback/LoadController.ts';

const source = await readFile(new URL('../src/features/transactions/viewmodels/derivedCategoryData.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText.replace("'./transactionFormatting'", JSON.stringify(new URL('../src/features/transactions/viewmodels/transactionFormatting.ts', import.meta.url).href));
const { categoryStatementMonths, loadCategoryBreakdown, loadDerivedCategoryPeriod, loadTransactionCategoryPeriod, transactionCategoryLists, summarizeCategoryBreakdown, summarizeDerivedCategories } =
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

test('all-time includes unused bank and custom definitions, while months show only actual effective categories', async () => {
  const own = [{ id: 1, name: 'Groceries', icon: 'custom-tea' }, { id: 2, name: 'Unused', icon: 'custom-car-insurance' }];
  const options = [{ provider: 'Bank A', transactionTypes: ['Other', 'Groceries', 'Fees', 'Unused'] },
    { provider: 'Bank B', transactionTypes: ['fees', 'Groceries', 'Travel'] }];
  const scopedRows = [...rows, { ...rows[3], provider: 'Bank A', category: 'fees' }];
  const calls = [];
  const client = {
    getAccounts: async () => [bankA, bankB], getCustomCategories: async () => own,
    getCategoryOptions: async () => options, getBankCategoryIcons: async () => [{ category: 'fees', icon: 'custom-car-wash' }],
    queryTransactions: async (queries) => { calls.push(queries); return { transactions: scopedRows }; },
  };
  const load = await loadTransactionCategoryPeriod(client, 'all', undefined, new AbortController().signal);
  assert.equal(load.month, 'all');
  assert.ok(calls[0].every(({ filter }) => filter.fromDate === null && filter.toDate === null));
  const all = transactionCategoryLists(load.transactions, load.custom, load.options, load.month, load.bankIcons);
  assert.deepEqual(all.custom.map(({ name, transactionCount, amount }) => [name, transactionCount, amount]), [
    ['Groceries', 3, 95], ['Unused', 0, 0],
  ]);
  assert.deepEqual(all.custom[0].providers, ['Bank A', 'Bank B']);
  assert.deepEqual(all.bank.map(({ name, transactionCount }) => [name, transactionCount]), [
    ['Fees', 2], ['Other', 0], ['Travel', 0],
  ]);
  assert.equal(all.bank.some(({ name }) => name === 'Groceries'), false);
  assert.equal(all.bank.find(({ name }) => name === 'Fees').bankIcon, 'custom-car-wash');
  assert.equal(all.bank.find(({ name }) => name === 'Travel').bankIcon, null);
  assert.equal(all.custom[0].bankIcon, undefined);
  const monthly = transactionCategoryLists(scopedRows, own, options, '2026-12');
  assert.deepEqual(monthly.custom.map(({ name }) => name), ['Groceries']);
  assert.equal(monthly.bank.length, 1);
  assert.deepEqual(monthly.bank[0].matches, [{ provider: 'Bank B', category: 'Fees' }, { provider: 'Bank A', category: 'fees' }]);
});

test('bank category details use exact spelling per provider rather than losing matches', async () => {
  const calls = [];
  const client = { getAccounts: async () => [bankA, bankB], queryTransactions: async (queries) => {
    calls.push(queries); return { transactions: [] };
  } };
  await loadCategoryBreakdown(client, 'Fees', 'all', new AbortController().signal, [
    { provider: 'Bank A', category: 'Fees' }, { provider: 'Bank B', category: 'fees' },
  ]);
  assert.deepEqual(calls[0].map(({ provider, filter }) => [provider, filter.category, filter.fromDate]),
    [['Bank A', 'Fees', null], ['Bank B', 'fees', null]]);
});

test('optional bank icon metadata failure never blocks real transaction category data', async () => {
  const custom = [{ id: 1, name: 'Groceries', icon: 'custom-tea' }];
  const result = await loadTransactionCategoryPeriod({
    getAccounts: async () => [bankA, bankB], getCustomCategories: async () => custom,
    getCategoryOptions: async () => [], getBankCategoryIcons: async () => { throw new Error('Offline icon metadata'); },
    queryTransactions: async () => ({ transactions: rows }),
  }, 'all', undefined, new AbortController().signal);
  assert.equal(result.bankIcons, undefined);
  assert.equal(transactionCategoryLists(result.transactions, result.custom, result.options, result.month).custom[0].transactionCount, 3);
});
