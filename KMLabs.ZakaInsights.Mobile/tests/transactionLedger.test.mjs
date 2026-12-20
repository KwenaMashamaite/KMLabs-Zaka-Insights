import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { groupLedgerByDate, ledgerAccountSuffix, ledgerAmount, ledgerDateLabel, ledgerRowKey, ledgerSortLabel, ledgerSummary, searchLedger, transactionAmountColor } from '../src/features/transactions/viewmodels/transactionLedgerPresentation.ts';
import { createTransactionFilter } from '../src/features/transactions/viewmodels/transactionFormatting.ts';
import { LoadController } from '../src/shared/feedback/LoadController.ts';

const formattingUrl = new URL('../src/features/transactions/viewmodels/transactionFormatting.ts', import.meta.url).href;
const source = await readFile(new URL('../src/features/transactions/viewmodels/loadTransactionLedger.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText
  .replace("'./transactionFormatting'", JSON.stringify(formattingUrl))
  .replace("'./transactionFilterDraft'", JSON.stringify(new URL('../src/features/transactions/viewmodels/transactionFilterDraft.ts', import.meta.url).href));
const { loadTransactionLedger } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));

function transaction(id, overrides = {}) {
  return {
    id, provider: 'Bank A', accountNumber: '12345678', date: '2026-11-18T10:00:00Z',
    description: 'Purchase ' + id, originalDescription: 'Purchase ' + id,
    category: 'Groceries', originalCategory: 'Groceries',
    moneyIn: null, moneyOut: 125.25, fee: null, isSplitParent: false,
    isMatchedInternalTransfer: false, ...overrides,
  };
}

const accounts = [
  { provider: 'Bank A', accountNumber: '12345678', statementMonths: ['2026-11-01'] },
  { provider: 'Bank B', accountNumber: '99887766', statementMonths: ['2026-10-01'] },
];
const summaries = [
  { name: 'Money in', total: 1200, items: [{ name: 'Salary', amount: 1200 }] },
  { name: 'Money out', total: 125.25, items: [{ name: 'Groceries', amount: 125.25 }] },
  { name: 'Fees', total: 5, items: [{ name: 'Bank fees', amount: 5 }] },
  { name: 'Net movement', total: 1069.75, items: [] },
];

test('empty and short ledgers preserve dates, signs, search and selected record identity', () => {
  assert.deepEqual(groupLedgerByDate([]), []);
  assert.deepEqual(searchLedger([], 'rent'), []);
  const first = transaction(7, { moneyIn: 1200, moneyOut: null, nameOverride: 'Salary' });
  const second = transaction(7, { provider: 'Bank B', date: '2026-11-17T23:00:00Z', description: 'Rent' });
  const third = transaction(8, { descriptionOverride: 'Coffee', moneyOut: null, fee: 5 });
  const rows = [first, second, third];
  const groups = groupLedgerByDate(rows);
  assert.deepEqual(groups.map((group) => [group.date, group.data.length]), [['2026-11-18', 2], ['2026-11-17', 1]]);
  assert.equal(groups[0].data[0], first);
  assert.equal(groups[1].data[0], second);
  assert.notEqual(ledgerRowKey(first), ledgerRowKey(second));
  assert.deepEqual(searchLedger(rows, '  SALARY '), [first]);
  assert.deepEqual(searchLedger(rows, 'coffee'), [third]);
  assert.deepEqual(searchLedger(rows, 'absent'), []);
  assert.equal(searchLedger(rows, ''), rows);
  assert.deepEqual(ledgerAmount(first), { amount: 1200, direction: 'in' });
  assert.deepEqual(ledgerAmount(second), { amount: 125.25, direction: 'out' });
  assert.deepEqual(ledgerAmount(third), { amount: 5, direction: 'out' });
  assert.deepEqual(ledgerAmount(transaction(9, { moneyOut: 0 })), { amount: 0, direction: 'unknown' });
  assert.deepEqual(ledgerAmount(transaction(9, { moneyOut: null })), { amount: null, direction: 'unknown' });
  assert.equal(ledgerAccountSuffix('12345678'), '•••• 5678');
  assert.match(ledgerDateLabel('2026-11-18'), /18.*November.*2026/);
});

test('large ledgers group and search without losing rows or confusing provider IDs', () => {
  const rows = Array.from({ length: 12000 }, (_, index) => transaction(index, {
    date: index < 8000 ? '2026-11-18T10:00:00Z' : '2026-11-17T10:00:00Z',
    description: index % 3 === 0 ? 'Rent' : 'Purchase',
    moneyOut: index + 0.25,
  }));
  const groups = groupLedgerByDate(rows);
  assert.deepEqual(groups.map((group) => group.data.length), [8000, 4000]);
  assert.equal(searchLedger(rows, 'rent').length, 4000);
  assert.equal(groups[1].data[3999], rows[11999]);
  assert.equal(ledgerRowKey(groups[1].data[3999]), ledgerRowKey(rows[11999]));
  assert.deepEqual(ledgerAmount(rows[11999]), { amount: 11999.25, direction: 'out' });
});

test('summary uses server totals and category amounts, including zero and missing values', () => {
  assert.deepEqual(ledgerSummary(summaries, 'in'), summaries[0]);
  assert.deepEqual(ledgerSummary(summaries, 'out').items, [{ name: 'Groceries', amount: 125.25 }]);
  assert.equal(ledgerSummary(summaries, 'fees').total, 5);
  assert.equal(ledgerSummary([{ name: 'IN', total: 0, items: [] }], 'in').total, 0);
  assert.equal(ledgerSummary([], 'out'), undefined);
});

test('refresh preserves scoped query and last good data on failure, guards overlap and recovers', async () => {
  const filter = {
    ...createTransactionFilter('2026-11'), providers: ['Bank B'], accountNumbers: ['99887766'],
    category: 'Groceries', description: 'Shop', flow: 'MoneyOut', minimumAmount: '10.50',
    maximumAmount: '900', sort: { sortBy: 1, direction: 2 },
  };
  const defaults = createTransactionFilter('2026-12');
  const calls = [];
  const first = transaction(12, { provider: 'Bank B', accountNumber: '99887766' });
  let attempt = 0;
  const client = {
    async getAccounts(signal) { assert.ok(signal instanceof AbortSignal); return accounts; },
    async queryTransactions(queries, signal) {
      calls.push(queries);
      assert.ok(signal instanceof AbortSignal);
      attempt += 1;
      if (attempt === 2) throw { statusCode: 0 };
      return { transactions: attempt === 1 ? [first] : [first, transaction(13)], summaries };
    },
  };
  const controller = new LoadController((signal, previous) => loadTransactionLedger(client, filter, defaults, signal, previous));
  await controller.activate();
  const before = controller.getSnapshot().data;
  assert.equal(before.filter, filter);
  assert.equal(before.transactions[0], first);
  assert.deepEqual(before.summaries, summaries);
  assert.deepEqual(calls[0], [{
    provider: 'Bank B',
    filter: {
      accountNumbers: ['99887766'], category: 'Groceries', description: 'Shop', flow: 2,
      fromDate: '2026-11-01T00:00:00.000Z', toDate: '2026-11-30T23:59:59.999Z',
      minimumAmount: 10.5, maximumAmount: 900, sort: { sortBy: 1, direction: 2 },
    },
  }]);
  const search = 'Purchase';
  const refresh = controller.refresh();
  assert.equal(controller.refresh(), refresh);
  await refresh;
  assert.equal(calls.length, 2);
  assert.equal(controller.getSnapshot().data, before);
  assert.equal(controller.getSnapshot().failure.kind, 'network');
  assert.deepEqual(searchLedger(controller.getSnapshot().data.transactions, search), [first]);
  assert.deepEqual(calls[1], calls[0]);
  await controller.refresh();
  assert.equal(controller.getSnapshot().data.transactions.length, 2);
  assert.equal(controller.getSnapshot().data.filter, filter);
  assert.equal(controller.getSnapshot().failure, null);
  controller.deactivate();
  await controller.refresh();
  assert.equal(calls.length, 3);
});

test('empty accounts and malformed results do not fabricate totals or erase prior data', async () => {
  const defaults = createTransactionFilter('2026-12');
  const signal = new AbortController().signal;
  let queried = false;
  const empty = await loadTransactionLedger({
    async getAccounts() { return []; },
    async queryTransactions() { queried = true; return { transactions: [], summaries: [] }; },
  }, undefined, defaults, signal, undefined);
  assert.deepEqual(empty, { accounts: [], filter: defaults, transactions: [], summaries: [] });
  assert.equal(queried, false);
  const result = await loadTransactionLedger({
    async getAccounts() { return accounts; },
    async queryTransactions() { return { transactions: [], summaries: [] }; },
  }, undefined, defaults, signal, undefined);
  assert.equal(result.filter.month, '2026-11');
  assert.deepEqual(result.summaries, []);
  await assert.rejects(loadTransactionLedger({
    async getAccounts() { return accounts; },
    async queryTransactions() { return { transactions: [], summaries: null }; },
  }, undefined, defaults, signal, result), /incomplete/);
});
test('refresh retains the selected default period when newer statements arrive', async () => {
  const defaults = createTransactionFilter('2026-12');
  let currentAccounts = accounts;
  const queries = [];
  const client = {
    async getAccounts() { return currentAccounts; },
    async queryTransactions(request) {
      queries.push(request);
      return { transactions: [], summaries: [
        { name: 'Money in', total: 0, items: [] },
        { name: 'Money out', total: 0, items: [] },
        { name: 'Fees', total: 0, items: [] },
      ] };
    },
  };
  const controller = new LoadController((signal, previous) => loadTransactionLedger(client, undefined, defaults, signal, previous));
  await controller.activate();
  currentAccounts = [{ ...accounts[0], statementMonths: ['2026-12-01', '2026-11-01'] }, accounts[1]];
  await controller.refresh();
  assert.equal(controller.getSnapshot().data.filter.month, '2026-11');
  assert.equal(queries[1][0].filter.fromDate, '2026-11-01T00:00:00.000Z');
  assert.equal(ledgerSummary(controller.getSnapshot().data.summaries, 'out').total, 0);
  assert.equal(ledgerSortLabel({ sortBy: 1, direction: 2 }), 'Newest first');
  assert.equal(ledgerSortLabel({ sortBy: 8, direction: 1 }), 'Amount ↑');
});
test('direction colors distinguish both flows from descriptions and keep unknown amounts neutral in both themes', () => {
  for (const colors of [
    { text: '#ffffff', positive: '#319b75', error: '#ff8f8f' },
    { text: '#111315', positive: '#227a5b', error: '#b3261e' },
  ]) {
    assert.equal(transactionAmountColor('in', colors), colors.positive);
    assert.equal(transactionAmountColor('out', colors), colors.error);
    assert.equal(transactionAmountColor('unknown', colors), colors.text);
    assert.equal(new Set(['in', 'out', 'unknown'].map((direction) => transactionAmountColor(direction, colors))).size, 3);
  }
});
