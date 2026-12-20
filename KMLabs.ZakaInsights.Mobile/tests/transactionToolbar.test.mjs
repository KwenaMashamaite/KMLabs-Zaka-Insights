import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const file = '../src/features/transactions/presentation/screens/TransactionsLedgerView.tsx';
const source = readFileSync(new URL(file, import.meta.url), 'utf8');
const js = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
}).outputText;
const jsx = (type, props) => ({ type, props });
function find(node, type) {
  return Array.isArray(node) ? node.flatMap((child) => find(child, type))
    : !node || typeof node !== 'object' ? []
      : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type), ...find(node.props.ListHeaderComponent, type)];
}

function harness(loaded) {
  let sortOpen = false;
  let filtersOpen = false;
  let hook = 0;
  const events = [];
  const filter = { sort: { sortBy: 1 } };
  const summaries = {};
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    'kmlabs.components.reactnative': { SearchActionToolbar: 'SearchActionToolbar' },
    react: { useCallback: (f) => f, useMemo: (f) => f(), useState: () => hook++ === 0 ? [sortOpen, (value) => { sortOpen = value; }] : [filtersOpen, (value) => { filtersOpen = value; }] },
    'react-native': { StyleSheet: { create: (v) => v }, SectionList: 'SectionList', Text: 'Text', View: 'View' },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { spacing: {}, typography: {} },
    transactionStyles: { createTransactionStyles: () => ({}) },
    TransactionFiltersView: { TransactionScopeView: 'TransactionScopeView' },
    useTransactionActionSheet: { useTransactionActionSheet: () => ({}) },
    useTransactionLedgerViewModel: { useTransactionLedgerViewModel: () => ({
      filter, summaries, search: 'Taxi', visibleTransactions: [], accounts: [], transactions: [],
      state: { data: loaded ? {} : undefined }, setSearch: (value) => events.push(['search', value]),
    }) },
    TransactionChanges: { useTransactionChangeListener() {} },
    useLoadRefreshControl: { useLoadRefreshControl() {} },
    SessionActivity: { useSessionInteraction: () => () => events.push(['interaction']) },
    transactionFormatting: { formatTransactionPeriod: () => 'April' },
    transactionFilterDraft: { hasSingleAccountScope: () => false },
    transactionLedgerPresentation: { groupLedgerByDate: () => [] },
  };
  const output = {};
  new Function('require', 'exports', js)((name) => {
    const key = name.split('/').at(-1);
    return modules[name] ?? modules[key] ?? { [key]: key };
  }, output);
  return {
    render: () => { hook = 0; return output.TransactionsLedgerView({ routeKey: 'ledger-1', navigation: { navigate: (...args) => events.push(args), setParams: (params) => events.push(['setParams', params]) } }); },
    events, filter, summaries,
  };
}

test('ledger actions share a toolbar below the tabs, with existing search, artwork and destinations', () => {
  const { render, events, filter, summaries } = harness(true);
  const tree = render();
  const list = find(tree, 'SectionList')[0];
  assert.equal(list.keyboardShouldPersistTaps, 'handled');
  assert.deepEqual(list.ListHeaderComponent.props.children.slice(0, 2).map(({ type }) => type), ['TransactionTabs', 'SearchActionToolbar']);
  const [{ search, actions }] = find(tree, 'SearchActionToolbar');
  assert.equal(search.props.appearance, 'embedded');
  assert.equal(search.props.value, 'Taxi');
  search.props.onChangeText('Groceries');
  assert.deepEqual(actions.map(({ label }) => label), ['Filters', 'Sort', 'Summary', 'Names']);
  assert.equal(actions[3].accessibilityLabel, 'Transaction names');
  assert.deepEqual(actions.map(({ renderIcon }) => renderIcon('text', 22).props.name), ['filter', 'sort', 'chart', 'edit']);
  for (const action of actions) action.onPress();
  assert.deepEqual(events, [
    ['search', 'Groceries'], ['Summary', { filter, summaries, searchActive: true }],
    ['TransactionNames', { originRouteKey: 'ledger-1' }],
  ]);
  assert.equal(find(render(), 'TransactionSortSheet').length, 1);
  const [filters] = find(render(), 'TransactionScopeView');
  assert.equal(filters.presentation, 'sheet');
  assert.equal(filters.filter, filter);
  filters.onApply({ ...filter, category: 'Food' });
  assert.deepEqual(events.at(-1), ['setParams', { filter: { ...filter, category: 'Food' } }]);
  assert.equal(find(render(), 'TransactionScopeView').length, 0);
});

test('Sort and Summary are unavailable until ledger data loads; Filters and Names remain enabled', () => {
  const [{ actions }] = find(harness(false).render(), 'SearchActionToolbar');
  assert.deepEqual(actions.map(({ disabled }) => Boolean(disabled)), [false, true, true, false]);
});

for (const mode of ['light', 'dark']) {
  test(`${mode} renders the installed toolbar with fixed search and an accessible bounded action rail`, async () => {
    const { getAppColors } = await import('../src/theme/appTheme.ts');
    const root = new URL('../node_modules/kmlabs.components.reactnative/dist/shared/components/', import.meta.url);
    const colors = getAppColors(mode);
    const layout = {};
    new Function('exports', readFileSync(new URL('actionToolbarLayout.js', root), 'utf8'))(layout);
    const React = { useState: (initial) => [initial === 0 ? 270 : initial, () => {}], useRef: () => ({ current: null }) };
    const mocks = {
      'react/jsx-runtime': { jsx, jsxs: jsx },
      react: React,
      'react-native': { I18nManager: { isRTL: false }, Pressable: 'Pressable', ScrollView: 'ScrollView', Text: 'Text', View: 'View',
        StyleSheet: { create: (v) => v, hairlineWidth: 1 }, useWindowDimensions: () => ({ fontScale: 1.5 }) },
      '../../theme/AppThemeProvider': { useAppTheme: () => ({ colors }) },
      '../../theme/compactLayoutTokens': { radius: {}, spacing: {}, typography: {} },
      './actionToolbarLayout': layout,
      './Controls': { Panel: 'Panel' },
    };
    const output = {};
    new Function('require', 'exports', readFileSync(new URL('SearchActionToolbar.js', root), 'utf8'))((name) => mocks[name], output);
    const actions = ['Filters', 'Sort', 'Summary', 'Names'].map((label, index) => ({
      id: label, label, accessibilityLabel: index === 3 ? 'Transaction names' : undefined,
      disabled: index === 1, renderIcon: (color) => jsx('Artwork', { color }), onPress() {},
    }));
    const render = (entries) => output.SearchActionToolbar({ search: jsx('Search', {}), actions: entries });
    const tree = render(actions);
    const [rail] = find(tree, 'ScrollView');
    assert.equal(rail.horizontal, true);
    assert.equal(rail.keyboardShouldPersistTaps, 'handled');
    assert.equal(find(rail.children, 'Search').length, 0);
    assert.equal(find(tree, 'Search').length, 1);
    assert.equal(find(tree, 'Pressable')[1].accessibilityState.disabled, true);
    assert.equal(find(tree, 'Pressable')[3].accessibilityLabel, 'Transaction names');
    assert.equal(find(tree, 'Artwork')[0].color, colors.text);
    assert.equal(find(render(actions.slice(0, 2)), 'ScrollView').length, 0);
    const overCapacity = render([...actions, ...actions.map((action) => ({ ...action, id: action.id + '-2' }))]);
    assert.equal(find(overCapacity, 'ScrollView').length, 0);
    assert.equal(find(overCapacity, 'Pressable').length, 8);
  });
}
