import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import ts from 'typescript';
import test from 'node:test';
import { CommonActions, StackActions, StackRouter } from '@react-navigation/routers';
import {
  accountKey, availableAccounts, commitTransactionDraft, copyTransactionFilter, hasSingleAccountScope, normalizeTransactionSort,
  selectedAccountKeys, toggleMultipleSelection, transactionMonthOptions, validatePeriod,
  validateTransactionDraft, validBound, validCalendarDate, withAccountKeys, withProviders,
} from '../src/features/transactions/viewmodels/transactionFilterDraft.ts';
import { buildProviderTransactionQueries, createTransactionFilter, dateRangeFilter, formatTransactionPeriod } from '../src/features/transactions/viewmodels/transactionFormatting.ts';
import { LoadController } from '../src/shared/feedback/LoadController.ts';
import { sortLedgerTransactions } from '../src/features/transactions/viewmodels/sortLedgerTransactions.ts';

const accounts = [
  { provider: 'Capitec', accountNumber: '11114821', accountType: 'Everyday', statementMonths: ['2026-12-01', '2026-11-01'] },
  { provider: 'Capitec', accountNumber: '22226295', accountType: 'Savings', statementMonths: ['2026-10-01'] },
  { provider: 'Discovery', accountNumber: '11114821', accountType: 'Credit card', statementMonths: ['2026-09-01'] },
];

test('bank and account selection is provider aware, including duplicate account numbers', () => {
  const initial = createTransactionFilter('2026-12');
  const capitec = withProviders(initial, accounts, ['Capitec']);
  assert.deepEqual(availableAccounts(accounts, capitec.providers), accounts.slice(0, 2));
  const one = withAccountKeys(capitec, accounts, [accountKey(accounts[0])]);
  assert.equal(hasSingleAccountScope(accounts, one), true);
  assert.deepEqual(one.accountNumbers, ['11114821']);
  const allBanks = withProviders(one, accounts, []);
  assert.deepEqual(selectedAccountKeys(accounts, allBanks), [accountKey(accounts[0])]);
  assert.equal(hasSingleAccountScope(accounts, allBanks), true);
  const two = withAccountKeys(allBanks, accounts, [accountKey(accounts[0]), accountKey(accounts[2])]);
  assert.deepEqual(two.accountNumbers, ['11114821']);
  assert.equal(hasSingleAccountScope(accounts, two), false);
  const discovery = withProviders(two, accounts, ['Discovery']);
  assert.deepEqual(selectedAccountKeys(accounts, discovery), [accountKey(accounts[2])]);
  assert.equal(hasSingleAccountScope(accounts, discovery), true);
  const changed = withProviders(one, accounts, ['Discovery']);
  assert.deepEqual(changed.accountNumbers, []);
  assert.deepEqual(selectedAccountKeys(accounts, changed), []);
  assert.equal(hasSingleAccountScope(accounts, changed), true);
  assert.deepEqual(initial, createTransactionFilter('2026-12'));
  assert.deepEqual(toggleMultipleSelection(['a'], 'b'), ['a', 'b']);
  assert.deepEqual(toggleMultipleSelection(['a', 'b'], 'a'), ['b']);
  assert.deepEqual(toggleMultipleSelection(['a'], '*'), []);
});

test('period choices follow selected accounts and validate real dates and boundaries', () => {
  const filter = withAccountKeys(createTransactionFilter('2026-12'), accounts, [accountKey(accounts[1])]);
  assert.deepEqual(transactionMonthOptions(accounts, filter), ['2026-12', '2026-10']);
  assert.equal(validCalendarDate('2024-02-29'), true);
  assert.equal(validCalendarDate('2025-02-29'), false);
  assert.equal(validCalendarDate('2026-13-01'), false);
  assert.equal(validCalendarDate('0000-01-01'), false);
  assert.ok(validatePeriod('2026-12-20', '2026-12-19'));
  assert.ok(validatePeriod('2026-02-30', '2026-03-01'));
  assert.equal(validatePeriod('2026-12-01', '2026-12-01'), undefined);
  const custom = { ...filter, fromDate: '2026-11-15', toDate: '2026-12-02' };
  assert.match(formatTransactionPeriod(custom), /15.*Nov.*2026.*02.*Dec.*2026/);
  assert.equal(dateRangeFilter(custom).fromDate, '2026-11-15T00:00:00.000Z');
  assert.equal(dateRangeFilter(custom).toDate, '2026-12-02T23:59:59.999Z');
  assert.ok(validateTransactionDraft({ ...custom, toDate: '2026-11-01' }, accounts).period);
});

test('amount validation covers empty, decimal, invalid and reversed bounds', () => {
  for (const value of ['', '0', '123.45', '12,5', ' 2.00 ']) assert.equal(validBound(value), true, value);
  for (const value of ['-1', 'NaN', '1e4', '1.234', '1,2,3', '99999999999999999999']) assert.equal(validBound(value), false, value);
  const initial = createTransactionFilter('2026-12');
  const invalid = { ...initial, minimumAmount: '900.00', maximumAmount: '100.00', minimumFee: 'bad' };
  const errors = validateTransactionDraft(invalid, accounts);
  assert.equal(errors.maximumAmount, 'Maximum must be at least the minimum.');
  assert.ok(errors.minimumFee);
  assert.equal(commitTransactionDraft(invalid, accounts), undefined);
  assert.equal(initial.minimumAmount, '');
});

test('advanced measures, flow, sort and provider-specific account payloads reach the API unchanged', () => {
  const draft = withAccountKeys({
    ...createTransactionFilter('2026-12'), fromDate: '2026-11-01', toDate: '2026-12-10',
    category: ' Groceries ', description: ' Shop ', flow: 'MoneyOut', minimumAmount: '10,50', maximumAmount: '900',
    minimumMoneyIn: '1', maximumMoneyIn: '2', minimumMoneyOut: '3', maximumMoneyOut: '4',
    minimumFee: '0', maximumFee: '5', minimumBalance: '6', maximumBalance: '7',
    sort: { sortBy: 7, direction: 1 },
  }, accounts, [accountKey(accounts[2])]);
  const committed = commitTransactionDraft(draft, accounts);
  assert.ok(committed);
  const payload = dateRangeFilter(committed);
  assert.deepEqual(payload, {
    accountNumbers: ['11114821'], category: 'Groceries', description: 'Shop', flow: 2,
    fromDate: '2026-11-01T00:00:00.000Z', toDate: '2026-12-10T23:59:59.999Z',
    minimumAmount: 10.5, maximumAmount: 900, minimumMoneyIn: 1, maximumMoneyIn: 2,
    minimumMoneyOut: 3, maximumMoneyOut: 4, minimumFee: 0, maximumFee: 5,
    minimumBalance: 6, maximumBalance: 7, sort: { sortBy: 7, direction: 1 },
  });
  assert.deepEqual(buildProviderTransactionQueries(accounts, ['Capitec', 'Discovery'], payload, committed.accountSelections),
    [{ provider: 'Discovery', filter: { ...payload, accountNumbers: ['11114821'] } }]);
  assert.equal('accountSelections' in payload, false);
});

test('balance requires a single account and stale selections cannot be applied', () => {
  const base = createTransactionFilter('2026-12');
  const balance = { ...base, minimumBalance: '10', sort: { sortBy: 7, direction: 2 } };
  assert.ok(validateTransactionDraft(balance, accounts).scope);
  assert.equal(commitTransactionDraft(balance, accounts), undefined);
  const single = withAccountKeys(balance, accounts, [accountKey(accounts[0])]);
  assert.ok(commitTransactionDraft(single, accounts));
  const missing = { ...single, accountSelections: [{ provider: 'Capitec', accountNumber: 'missing' }] };
  assert.ok(validateTransactionDraft(missing, accounts).scope);
  assert.equal(commitTransactionDraft(missing, accounts), undefined);
});

test('draft edits, clearing and cancellation leave the active ledger intact until Apply', () => {
  const router = StackRouter({ initialRouteName: 'Ledger' });
  const options = { routeNames: ['Ledger', 'Filters'], routeParamList: {}, routeGetIdList: {} };
  const active = { ...createTransactionFilter('2026-12'), category: 'Rent', providers: ['Capitec'] };
  let state = router.getInitialState(options);
  state = router.getStateForAction(state, StackActions.replace('Ledger', { filter: active }), options);
  const ledgerKey = state.routes[0].key;
  state = router.getStateForAction(state, StackActions.push('Filters', { filter: active }), options);
  const draft = copyTransactionFilter(active);
  draft.providers.push('Discovery');
  draft.sort.direction = 1;
  const cleared = createTransactionFilter(active.month);
  assert.equal(active.category, 'Rent');
  assert.deepEqual(active.providers, ['Capitec']);
  assert.equal(active.sort.direction, 2);
  const cancelled = router.getStateForAction(state, CommonActions.goBack(), options);
  assert.equal(cancelled.routes[0].key, ledgerKey);
  assert.deepEqual(cancelled.routes[0].params.filter, active);
  assert.equal(cleared.category, '');
  const committed = commitTransactionDraft(draft, accounts);
  const applied = router.getStateForAction(state, StackActions.popTo('Ledger', { filter: committed }), options);
  assert.equal(applied.routes.length, 1);
  assert.equal(applied.routes[0].key, ledgerKey);
  assert.deepEqual(applied.routes[0].params.filter.providers, ['Capitec', 'Discovery']);
  assert.equal(applied.routes[0].params.filter.sort.direction, 1);
  assert.equal(active.sort.direction, 2);
});

test('combined ledger sorting respects field and direction without mutating API data', () => {
  const rows = [
    { id: 1, provider: 'Capitec', date: '2026-12-01', description: 'Zebra', category: 'Food', moneyOut: 20, balance: 50 },
    { id: 2, provider: 'Discovery', date: '2026-12-03', description: 'Apple', category: 'Travel', moneyIn: 100, balance: null },
    { id: 3, provider: 'Capitec', date: '2026-12-02', description: 'Bread', category: 'Food', fee: 5, balance: 10 },
  ];
  const ids = (sortBy, direction) => sortLedgerTransactions(rows, { sortBy, direction }).map((row) => row.id);
  assert.deepEqual(ids(1, 2), [2, 3, 1]);
  assert.deepEqual(ids(2, 1), [2, 3, 1]);
  assert.deepEqual(ids(3, 1), [3, 1, 2]);
  assert.deepEqual(ids(4, 2), [2, 3, 1]);
  assert.deepEqual(ids(5, 2), [1, 2, 3]);
  assert.deepEqual(ids(6, 2), [3, 2, 1]);
  assert.deepEqual(ids(7, 1), [3, 1, 2]);
  assert.deepEqual(ids(8, 2), [2, 1, 3]);
  assert.deepEqual(ids(9, 1), [2, 3, 1]);
  assert.deepEqual(rows.map((row) => row.id), [1, 2, 3]);
});
test('failed metadata refresh keeps the draft and the ledger query uses the committed scope', async () => {
  const active = createTransactionFilter('2026-12');
  const draft = withAccountKeys({ ...copyTransactionFilter(active), fromDate: '2026-11-02', toDate: '2026-11-30',
    minimumMoneyIn: '50', sort: { sortBy: 8, direction: 2 } }, accounts, [accountKey(accounts[2])]);
  let calls = 0;
  const controller = new LoadController(async () => {
    if (++calls === 2) throw { statusCode: 0 };
    return accounts;
  });
  await controller.activate();
  await controller.refresh();
  assert.equal(controller.getSnapshot().data, accounts);
  assert.equal(controller.getSnapshot().failure.kind, 'network');
  assert.equal(draft.minimumMoneyIn, '50');
  assert.deepEqual(active, createTransactionFilter('2026-12'));
  const committed = commitTransactionDraft(draft, controller.getSnapshot().data);
  const source = await readFile(new URL('../src/features/transactions/viewmodels/loadTransactionLedger.ts', import.meta.url), 'utf8');
  const formattingUrl = new URL('../src/features/transactions/viewmodels/transactionFormatting.ts', import.meta.url).href;
  const compiled = ts.transpileModule(source, {
    compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
  }).outputText.replace("'./transactionFormatting'", JSON.stringify(formattingUrl))
    .replace("'./transactionFilterDraft'", JSON.stringify(new URL('../src/features/transactions/viewmodels/transactionFilterDraft.ts', import.meta.url).href));
  const { loadTransactionLedger } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));
  let queries;
  const result = await loadTransactionLedger({
    async getAccounts() { return accounts; },
    async queryTransactions(value) { queries = value; return { transactions: [], summaries: [] }; },
  }, committed, active, new AbortController().signal, undefined);
  assert.equal(result.filter, committed);
  assert.equal(queries.length, 1);
  assert.equal(queries[0].provider, 'Discovery');
  assert.deepEqual(queries[0].filter.accountNumbers, ['11114821']);
  assert.equal(queries[0].filter.fromDate, '2026-11-02T00:00:00.000Z');
  assert.equal(queries[0].filter.toDate, '2026-11-30T23:59:59.999Z');
  assert.equal(queries[0].filter.minimumMoneyIn, 50);
  assert.deepEqual(queries[0].filter.sort, { sortBy: 8, direction: 2 });
});
test('balance sort falls back only outside a single-account scope', () => {
  const base = createTransactionFilter('2026-12');
  const balance = { ...base, sort: { sortBy: 7, direction: 1 } };
  const one = withAccountKeys(balance, accounts, [accountKey(accounts[0])]);
  assert.equal(normalizeTransactionSort(one, accounts), one);
  assert.deepEqual(normalizeTransactionSort(balance, accounts), base);
  const amount = { ...base, sort: { sortBy: 8, direction: 1 } };
  assert.equal(normalizeTransactionSort(amount, accounts), amount);
});