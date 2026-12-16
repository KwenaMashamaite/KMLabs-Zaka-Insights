import { pagerIndex as homeBalanceIndex, pagerIndexForOffset as homeBalancePage } from 'kmlabs.components.reactnative/pagerSelection';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { homeBalance, homeCashFlow, homePeriod, homeRecent } from '../src/features/home/models/homeFinancialData.ts';
import { LoadController } from '../src/shared/feedback/LoadController.ts';

const source = await readFile(new URL('../src/features/home/viewmodels/homeFinancialRequests.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext } }).outputText
  .replace("'../models/homeFinancialData'", JSON.stringify(new URL('../src/features/home/models/homeFinancialData.ts', import.meta.url).href));
const { createHomeFinancialRequests } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));

function account(overrides = {}) {
  return {
    provider: 'Capitec', accountNumber: '100', accountType: 'Current', kind: 1, name: 'Everyday',
    currentBalance: 1250, statementFromDate: '2026-12-01T00:00:00Z',
    statementToDate: '2026-12-14T00:00:00Z', statementMonths: ['2026-12-01T00:00:00Z'],
    statementHistory: [], ...overrides,
  };
}

function transaction(overrides = {}) {
  return {
    provider: 'Capitec', id: 1, accountNumber: '100', date: '2026-12-12T00:00:00Z',
    description: 'Groceries', originalDescription: 'Groceries', category: 'Food',
    originalCategory: 'Food', moneyOut: 150, isSplitParent: false, isMatchedInternalTransfer: false,
    ...overrides,
  };
}

function summaries(incoming = 500, outgoing = 150, net = 350) {
  return [
    { name: 'Money in', total: incoming, items: [] },
    { name: 'Money out', total: outgoing, items: [] },
    { name: 'Net movement', total: net, items: [] },
  ];
}

function deferred() {
  let resolve;
  let reject;
  const promise = new Promise((yes, no) => { resolve = yes; reject = no; });
  return { promise, resolve, reject };
}

test('balances retain authoritative amounts, including negative credit and genuine zero, without double counting', () => {
  const data = homeBalance([
    account({ currentBalance: 0.1 }),
    account({ accountNumber: '101', currentBalance: 0.2 }),
    account({ provider: ' CAPITEC ', currentBalance: 999, statementToDate: '2026-12-10' }),
    account({ provider: 'New Provider', accountNumber: '100', currentBalance: 900.02, statementToDate: '2026-12-11' }),
    account({ accountNumber: '200', kind: 'Credit', currentBalance: -35.23, availableBalance: 4964.77, creditLimit: 5000 }),
    account({ accountNumber: '300', kind: '3', currentBalance: 0 }),
    account({ accountNumber: '400', kind: 'Savings', currentBalance: 999, statementToDate: null }),
    account({ accountNumber: '500', kind: 3, currentBalance: NaN }),
    account({ accountNumber: '501', kind: 3, currentBalance: null }),
    account({ accountNumber: '600', kind: 'Unknown', currentBalance: 250 }),
  ]);
  assert.equal(data.accounts.length, 9);
  assert.deepEqual(data.groups.map(({ kind, total, providers }) => [kind, total, providers.map(({ provider, total }) => [provider, total])]), [
    ['transactional', 900.32, [['Capitec', 0.3], ['New Provider', 900.02]]],
    ['credit', -35.23, [['Capitec', -35.23]]],
    ['savings', 0, [['Capitec', 0]]],
  ]);
  assert.equal(data.groups[2].providers[0].reportedCount, 1);
  assert.equal(data.groups[2].providers[0].accountCount, 4);
  assert.equal(data.accounts.find(({ accountNumber }) => accountNumber === '400').amount, null);
  assert.equal(data.missingCount, 3);
  assert.equal(data.unclassifiedCount, 1);
  assert.equal(data.mixedDates, true);
  assert.equal(homeBalance([account({ currentBalance: null })]).groups[0].total, null);
  assert.equal(homeBalance([account()]).mixedDates, false);
});

test('pager follows identity through additions, falls back safely on removals, and clamps swipe offsets', () => {
  const original = homeBalance([account({ accountNumber: '200', name: 'B' }), account({ accountNumber: '300', name: 'C' })]);
  const selected = original.accounts[1].key;
  const refreshed = homeBalance([account({ accountNumber: '100', name: 'A' }), account({ accountNumber: '300', name: 'C' }), account({ accountNumber: '200', name: 'B' })]);
  assert.equal(homeBalanceIndex(original.accounts, selected), 1);
  assert.equal(homeBalanceIndex(refreshed.accounts, selected), 2);
  assert.equal(homeBalanceIndex(refreshed.accounts.slice(0, 2), selected), 0);
  assert.equal(homeBalanceIndex([], selected), 0);
  assert.equal(homeBalancePage(800, 320, 1), 0);
  assert.equal(homeBalancePage(-20, 320, 3), 0);
  assert.equal(homeBalancePage(319, 320, 3), 1);
  assert.equal(homeBalancePage(30_450, 320, 100), 95);
  assert.equal(homeBalancePage(40_000, 320, 100), 99);
  assert.equal(homeBalancePage(300, 0, 3), 0);
  assert.equal(homeBalancePage(300, 320, 0), 0);
});

test('period follows the latest statement date and describes partial account coverage', () => {
  const period = homePeriod([
    account(),
    account({ accountNumber: '200', statementFromDate: '2026-11-01', statementToDate: '2026-11-30', statementMonths: ['2026-11-01'] }),
  ]);
  assert.deepEqual(period, {
    month: '2026-12', fromDate: '2026-12-01T00:00:00.000Z', toDate: '2026-12-14T23:59:59.999Z',
    latestStatementDate: '2026-12-14', accountCount: 2, coveredCount: 1, completeCount: 1,
  });
  const leap = homePeriod([account({ statementToDate: null, statementFromDate: null, statementMonths: ['2024-02'] })]);
  assert.equal(leap.toDate, '2024-02-29T23:59:59.999Z');
  assert.equal(leap.latestStatementDate, null);
  assert.equal(homePeriod([account({ statementToDate: '2026-02-31', statementMonths: [] })]), null);
  assert.equal(homePeriod([]), null);
});

test('cash flow uses server summaries for split and transfer treatment, including fees', () => {
  const period = homePeriod([account()]);
  const rows = [
    transaction({ id: 1, isSplitParent: true, moneyOut: 150 }),
    transaction({ id: 2, parentTransactionId: 1, moneyOut: 100 }),
    transaction({ id: 3, parentTransactionId: 1, moneyOut: 50 }),
    transaction({ id: 4, isMatchedInternalTransfer: true, moneyOut: 900 }),
    transaction({ id: 5, provider: 'Discovery', isMatchedInternalTransfer: true, moneyIn: 900, moneyOut: null }),
  ];
  assert.deepEqual(homeCashFlow(period, summaries(0, 150, -155), rows), {
    period, moneyIn: 0, moneyOut: 150, net: -155, partial: false,
  });
  assert.deepEqual(homeCashFlow(period, summaries(0, 0, 0), []), {
    period, moneyIn: 0, moneyOut: 0, net: 0, partial: false,
  });
  assert.deepEqual(homeCashFlow(period, summaries(0, 0, 0), [
    transaction({ moneyOut: null, moneyIn: null, fee: null }),
  ]), { period, moneyIn: null, moneyOut: null, net: null, partial: true });
  assert.equal(homeCashFlow(period, [{ name: 'Money in', total: 0, items: [] }], []).moneyOut, null);
  assert.equal(homeCashFlow({ ...period, completeCount: 0 }, summaries(), []).partial, true);
});

test('recent activity sorts across providers, excludes split parents, and preserves signed or missing amounts', () => {
  const rows = [
    transaction({ id: 1, date: '2026-12-15', isSplitParent: true }),
    transaction({ id: 2, date: '2026-12-14', parentTransactionId: 1, moneyOut: 25, nameOverride: 'Lunch' }),
    transaction({ id: 3, provider: 'Discovery', date: '2026-12-16', moneyOut: null, moneyIn: 300, isMatchedInternalTransfer: true }),
    transaction({ id: 4, date: '2026-12-13', moneyOut: null, fee: null }),
    transaction({ id: 5, date: '2026-12-01' }),
  ];
  assert.deepEqual(homeRecent(rows), [
    { key: 'Discovery:3', provider: 'Discovery', description: 'Groceries', date: '2026-12-16', amount: 300, isTransfer: true },
    { key: 'Capitec:2', provider: 'Capitec', description: 'Lunch', date: '2026-12-14', amount: -25, isTransfer: false },
    { key: 'Capitec:4', provider: 'Capitec', description: 'Groceries', date: '2026-12-13', amount: null, isTransfer: false },
  ]);
  assert.equal(homeRecent([transaction({ moneyOut: 0 })])[0].amount, 0);
  assert.equal(homeRecent([transaction({ moneyIn: 0, moneyOut: 12 })])[0].amount, -12);
  assert.equal(homeRecent([transaction({ moneyIn: 0, moneyOut: 0, fee: 3 })])[0].amount, -3);
  assert.equal(homeRecent([transaction({ moneyOut: null, fee: 7 })])[0].amount, -7);
  assert.equal(homeRecent([transaction({ moneyIn: 5, moneyOut: 2 })])[0].amount, null);
  assert.deepEqual(homeRecent([transaction({ date: 'invalid' })]), []);
});

test('panels share account metadata and query all providers with the correct period and account scope', async () => {
  const pending = deferred();
  const calls = [];
  let accountCalls = 0;
  const requests = createHomeFinancialRequests({
    getAccounts: () => { accountCalls += 1; return pending.promise; },
    queryTransactions: async (queries, signal) => {
      calls.push({ queries, signal });
      return { transactions: [transaction()], summaries: summaries() };
    },
  });
  const signal = new AbortController().signal;
  const results = Promise.all([requests.balance(signal), requests.cashFlow(signal), requests.recent(signal)]);
  assert.equal(accountCalls, 1);
  pending.resolve([account(), account({ provider: 'Discovery', accountNumber: '200', kind: 3 })]);
  const [balance, flow, recent] = await results;
  assert.deepEqual(balance.accounts.map(({ amount }) => amount), [1250, 1250]);
  assert.equal(flow.moneyOut, 150);
  assert.equal(recent[0].amount, -150);
  assert.equal(calls.length, 2);
  const periodQueries = calls.find(({ queries }) => queries[0].filter.fromDate).queries;
  const recentQueries = calls.find(({ queries }) => !queries[0].filter.fromDate).queries;
  assert.deepEqual(periodQueries.map(({ provider, filter }) => [provider, filter.accountNumbers]), [
    ['Capitec', ['100']], ['Discovery', ['200']],
  ]);
  assert.deepEqual(periodQueries[0].filter, {
    accountNumbers: ['100'], fromDate: '2026-12-01T00:00:00.000Z', toDate: '2026-12-14T23:59:59.999Z',
    sort: { sortBy: 1, direction: 2 },
  });
  assert.equal(recentQueries[0].filter.fromDate, undefined);
  assert.ok(calls.every((call) => call.signal === signal));
});

test('empty accounts skip transaction requests and missing metadata never invents a period', async () => {
  let items = [];
  let queries = 0;
  const requests = createHomeFinancialRequests({
    getAccounts: async () => items,
    queryTransactions: async () => { queries += 1; return { transactions: [], summaries: [] }; },
  });
  const signal = new AbortController().signal;
  assert.deepEqual((await requests.balance(signal)).accounts, []);
  assert.deepEqual(await requests.cashFlow(signal), { period: null, moneyIn: null, moneyOut: null, net: null, partial: false });
  assert.deepEqual(await requests.recent(signal), []);
  items = [account({ statementToDate: null, statementMonths: [] })];
  assert.equal((await requests.cashFlow(signal)).period, null);
  assert.equal(queries, 0);
});

test('independent failures retain prior panel data, retry and prevent overlapping refreshes', async () => {
  let fail = false;
  const pending = deferred();
  let calls = 0;
  const requests = createHomeFinancialRequests({
    getAccounts: async () => [account()],
    queryTransactions: async (queries) => {
      calls += 1;
      if (fail && queries[0].filter.fromDate) { throw { statusCode: 0 }; }
      return { transactions: [transaction()], summaries: summaries() };
    },
  });
  const balance = new LoadController(requests.balance);
  const cash = new LoadController(requests.cashFlow);
  const recent = new LoadController(requests.recent);
  await Promise.all([balance.activate(), cash.activate(), recent.activate()]);
  const previous = cash.getSnapshot().data;
  fail = true;
  const refresh = cash.refresh();
  assert.equal(cash.refresh(), refresh);
  await Promise.all([refresh, balance.refresh(), recent.refresh()]);
  assert.deepEqual({ ...cash.getSnapshot(), failure: { kind: cash.getSnapshot().failure?.kind } }, { data: previous, failure: { kind: 'network' }, activity: 'idle' });
  assert.equal(balance.getSnapshot().failure, null);
  assert.equal(recent.getSnapshot().data[0].description, 'Groceries');
  assert.equal(calls, 4);
  fail = false;
  await cash.refresh();
  assert.equal(cash.getSnapshot().failure, null);
  const first = new LoadController(async () => pending.promise);
  const flight = first.activate();
  first.deactivate();
  pending.resolve('stale');
  await flight;
  assert.equal(first.getSnapshot().data, undefined);
});

test('a cancelled reader does not cancel shared metadata until all readers leave', async () => {
  const pending = deferred();
  let sharedSignal;
  const requests = createHomeFinancialRequests({
    getAccounts: (signal) => { sharedSignal = signal; return pending.promise; },
    queryTransactions: async () => ({ transactions: [], summaries: summaries(0, 0, 0) }),
  });
  const first = new AbortController();
  const second = new AbortController();
  const one = requests.balance(first.signal);
  const two = requests.balance(second.signal);
  first.abort();
  await assert.rejects(one, { name: 'AbortError' });
  assert.equal(sharedSignal.aborted, false);
  second.abort();
  await assert.rejects(two, { name: 'AbortError' });
  assert.equal(sharedSignal.aborted, true);
  pending.resolve([]);
});

test('malformed responses fail instead of showing fabricated zeroes', async () => {
  const requests = createHomeFinancialRequests({
    getAccounts: async () => [account()],
    queryTransactions: async () => ({}),
  });
  const signal = new AbortController().signal;
  await assert.rejects(requests.cashFlow(signal), /Incomplete transaction response/);
  await assert.rejects(requests.recent(signal), /Incomplete transaction response/);
});
