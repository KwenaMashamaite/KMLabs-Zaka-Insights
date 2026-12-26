import assert from 'node:assert/strict';
import test from 'node:test';
import { readFileSync } from 'node:fs';
import { runInNewContext } from 'node:vm';
import ts from 'typescript';

const code = path => readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');
const root = 'features/insights/';
const scope = { providers: ['capitec'], accountSelections: [{ provider: 'capitec', accountNumber: 'test' }],
  month: '2026-12', category: '', description: '', accountNumbers: [], minimumAmount: '', maximumAmount: '', sort: {} };
const period = { from: '2026-12-01T00:00:00Z', to: '2026-12-23T00:00:00Z', complete: true, hasRecords: true };
const comparison = { ...period, from: '2026-11-01T00:00:00Z', to: '2026-11-23T00:00:00Z' };
const position = { dataThrough: period.to, cash: 1000, savings: 2000, debt: 100, net: 2900, debtCategories: [], complete: true };
const category = { name: 'Fuel', flow: 'moneyOut', current: 3090, previous: 2160, change: 930, count: 6, previousCount: 4,
  average: 515, previousAverage: 540, frequencyImpact: 1080, averageImpact: -150,
  merchants: [{ name: 'Recorded merchant', amount: 3090, count: 6, previousAmount: 2160, previousCount: 4 }],
  explanation: 'Six recorded payments compared with four.' };
const snapshot = {
  period, comparison, movement: { income: 32000, spending: 23580, fees: 20, net: 8420, percentSpent: 74 },
  previousMovement: { income: 32000, spending: 22340, fees: 20, net: 9660, percentSpent: 70 },
  categories: [category], findings: [], position, accountCount: 1, allAccounts: false, availableMonths: ['2026-12'],
};
const element = (type, props) => ({ type, props });
function compile(path, require) {
  const module = { exports: {} };
  const output = ts.transpileModule(code(path), { compilerOptions: { jsx: ts.JsxEmit.ReactJSX, module: ts.ModuleKind.CommonJS } }).outputText;
  runInNewContext(output, { module, exports: module.exports, require, Date, Intl, Map, Set, Math, JSON, Error, Number, AbortController });
  return module.exports;
}
function render(data, route, events = {}) {
  const theme = { colors: { feedback: { info: {}, error: {}, success: {} } }, themeMode: 'dark' };
  const mocks = {
    'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
    react: { useState: initial => [typeof initial === 'function' ? initial() : initial, () => {}], useCallback: callback => callback },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: value => value, hairlineWidth: 1 } },
    'react-native-svg': { default: 'Svg', Circle: 'Circle' },
  };
  const view = compile(root + 'presentation/InsightsOverviewView.tsx', id => {
    if (mocks[id]) return mocks[id];
    if (id.endsWith('/AppThemeProvider')) return { useAppTheme: () => theme };
    if (id.endsWith('/layoutTokens')) return { spacing: { sm: 8, md: 12, xs: 4 }, typography: {} };
    if (id.endsWith('/useWorkspacePosition')) return { useWorkspacePosition: (_name, value) => [value, () => {}] };
    if (id.endsWith('/useLoadBoundary')) return { useLoadBoundary: () => ({ data, activity: 'idle', refresh() {} }) };
    if (id.endsWith('/useLoadRefreshControl')) return { useLoadRefreshControl: () => undefined };
    if (id.endsWith('/SessionActivity')) return { useSessionInteraction: () => () => {} };
    if (id.endsWith('/CategoryIconPreferences')) return { useCategoryIconPreferences: () => ({ iconFor: () => undefined }) };
    if (id.endsWith('/transactionFormatting')) return { formatMoney: n => 'R' + n, formatTransactionPeriod: () => 'December' };
    const name = id.split('/').at(-1);
    return { [name]: name, ...(name === 'TransactionCategoryBadge' ? { TransactionCategoryArtwork: 'Artwork' } : {}) };
  });
  return expand(view.InsightsOverviewView({ client: {}, scope, route, onPeriod() {}, onFilters() {}, onOpenUploads() {},
    onOpen: events.open ?? (() => {}), onFinding() {}, onOpenTransactions: events.transactions ?? (() => {}),
    onOpenAccounts() {}, onOpenBudgets() {}, onOpenCategorySettings() {}, onOpenSavings() {}, onOpenLoans() {} }));
}
function expand(value) {
  if (Array.isArray(value)) return value.map(expand);
  if (!value || typeof value !== 'object') return value;
  if (typeof value.type === 'function') return expand(value.type(value.props));
  return { ...value, props: { ...value.props, children: expand(value.props?.children) } };
}
function nodes(value) {
  if (Array.isArray(value)) return value.flatMap(nodes);
  if (!value || typeof value !== 'object') return [value];
  return [value, ...nodes(value.props?.children)];
}
const allText = tree => nodes(tree).filter(value => typeof value === 'string' || typeof value === 'number').join(' ');
test('positive and negative scenarios use server values and do not display the unavailable agent selector', () => {
  const positive = allText(render(snapshot, { view: 'overview' }));
  assert.match(positive, /Income exceeded spending by/);
  assert.match(positive, /R8420/);
  const negative = allText(render({ ...snapshot, movement: { income: 22000, spending: 23580, net: -1580, fees: 20, percentSpent: 107 } }, { view: 'overview' }));
  assert.match(negative, /Spending exceeded income by/);
  assert.match(negative, /R1580/);
  assert.doesNotMatch(negative, /Agent insights unavailable/);
});
test('partial data does not imply a genuine surplus or available comparison', () => {
  const limited = { ...snapshot, period: { ...period, complete: false }, previousMovement: null };
  const overview = allText(render(limited, { view: 'overview' }));
  assert.match(overview, /Recorded net movement/);
  assert.match(overview, /Some statement data is missing/);
  assert.doesNotMatch(overview, /Income exceeded spending by/);
  assert.match(allText(render(limited, { view: 'spending' })), /Not enough comparable information/);
});
test('category detail uses the API frequency and average decomposition and preserves exact merchant context', () => {
  let opened;
  const tree = render(snapshot, { view: 'category', category: 'Fuel', flow: 'moneyOut' }, { transactions: (target, dates) => { opened = { target, dates }; } });
  const text = allText(tree);
  assert.match(text, /R930 increase/);
  assert.match(text, /R1080/);
  assert.match(text, /R150/);
  const merchant = nodes(tree).find(node => node?.type === 'Pressable' && allText(node).includes('Recorded merchant'));
  assert.ok(merchant);
  merchant.props.onPress();
  assert.equal(opened.target.category, 'Fuel');
  assert.equal(opened.target.merchant, 'Recorded merchant');
  assert.equal(opened.dates.to, period.to);
});
test('category tabs and net position render from separate scoped and all-account data', () => {
  const breakdown = render(snapshot, { view: 'categories' });
  assert.match(allText(breakdown), /Fuel/);
  assert.equal(nodes(breakdown).find(node => node?.type === 'PanelTabs').props.options.length, 3);
  const net = allText(render(snapshot, { view: 'position' }));
  assert.match(net, /Cash and savings exceed recorded debt by R2900/);
  assert.match(net, /All accounts/);
});
test('API client reuses fresh scoped results for drill-down and refreshes when requested', async () => {
  const { InsightsOverviewClient } = compile(root + 'services/InsightsOverviewClient.ts', id => {
    if (id.endsWith('/ApiHttpError')) return { ApiHttpError: Error };
    if (id.endsWith('/transactionFormatting')) return { dateRangeFilter: value => ({ fromDate: value.fromDate ?? '2026-12-01', toDate: value.toDate ?? '2026-12-31', category: value.category }) };
    throw new Error(id);
  });
  const calls = [];
  const client = new InsightsOverviewClient({ request: async (...args) => {
    calls.push(args);
    return { ok: true, body: JSON.stringify({ data: args[0].endsWith('/transactions') ? { transactions: [], total: 0, offset: 0 } : snapshot }) };
  } });
  const signal = new AbortController().signal;
  await client.load(signal, scope);
  await client.load(signal, scope);
  assert.equal(calls.length, 1);
  assert.equal(calls[0][2].accounts[0].provider, 'capitec');
  assert.equal(calls[0][2].useLatestCoveredDay, true);
  await client.load(signal, scope, true);
  await client.load(signal, { ...scope, category: 'Food' });
  assert.equal(calls.length, 3);
  await client.transactions({ ...scope, fromDate: '2026-12-01', toDate: '2026-12-23' }, 'moneyOut', 'Fuel', 'Recorded merchant', 50, signal);
  assert.equal(calls.at(-1)[2].scope.useLatestCoveredDay, false);
  assert.equal(calls.at(-1)[2].merchant, 'Recorded merchant');
  assert.equal(calls.at(-1)[2].offset, 50);
});
