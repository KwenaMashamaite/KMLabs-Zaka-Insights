import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import * as ledger from '../src/features/transactions/viewmodels/transactionLedgerPresentation.ts';
import * as draft from '../src/features/transactions/viewmodels/transactionFilterDraft.ts';
import { createTransactionFilter, latestStatementMonth } from '../src/features/transactions/viewmodels/transactionFormatting.ts';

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

function harness(loaded, overrides = {}, accounts = [{ provider: 'Discovery', accountNumber: '1234', statementMonths: ['2026-12'] }]) {
  let sortOpen = false;
  let filtersOpen = false;
  let hook = 0;
  const events = [];
  const filter = { ...createTransactionFilter('2026-12'), ...overrides };
  const summaries = {};
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    'kmlabs.components.reactnative': { SearchActionToolbar: 'SearchActionToolbar' },
    react: { useCallback: (f) => f, useMemo: (f) => f(), useState: () => hook++ === 0 ? [sortOpen, (value) => { sortOpen = value; }] : [filtersOpen, (value) => { filtersOpen = value; }] },
    'react-native': { StyleSheet: { create: (v) => v }, SectionList: 'SectionList', Text: 'Text', View: 'View' },
    AppThemeProvider: { useAppTheme: () => ({ colors: { feedback: { info: {} } } }) },
    layoutTokens: { spacing: {}, typography: {}, radius: {} },
    transactionStyles: { createTransactionStyles: () => ({}) },
    TransactionFiltersView: { TransactionScopeView: 'TransactionScopeView' },
    TransactionFilteredEmptyState: { TransactionFilteredEmptyState: 'TransactionFilteredEmptyState' },
    useTransactionActionSheet: { useTransactionActionSheet: () => ({}) },
    useTransactionLedgerViewModel: { useTransactionLedgerViewModel: () => ({
      filter, summaries, search: 'Taxi', visibleTransactions: [], accounts, transactions: [],
      state: { data: loaded ? {} : undefined }, setSearch: (value) => events.push(['search', value]), setSort: (value) => { events.push(['sort', value]); filter.sort = value; },
    }) },
    TransactionChanges: { useTransactionChangeListener() {} },
    useLoadRefreshControl: { useLoadRefreshControl() {} },
    SessionActivity: { useSessionInteraction: () => () => events.push(['interaction']) },
    transactionFormatting: { formatTransactionPeriod: () => 'December 2026', latestStatementMonth },
    transactionFilterDraft: draft,
    transactionLedgerPresentation: ledger,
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
  assert.deepEqual(list.ListHeaderComponent.props.children.slice(0, 3).map(({ type }) => type), ['TransactionTabs', 'View', 'SearchActionToolbar']);
  const [{ search, actions }] = find(tree, 'SearchActionToolbar');
  assert.equal(search.props.appearance, 'embedded');
  assert.equal(search.props.value, 'Taxi');
  search.props.onChangeText('Groceries');
  assert.deepEqual(actions.map(({ label }) => label), ['Filters', 'Newest first', 'Reset', 'Summary', 'Names']);
  assert.equal(actions[4].accessibilityLabel, 'Transaction names');
  assert.equal(actions[2].accessibilityLabel, 'Reset filters');
  assert.equal(actions[2].disabled, true);
  assert.deepEqual(actions.map(({ renderIcon }) => renderIcon('text', 22).props.name), ['filter', 'sort', 'undo', 'chart', 'edit']);
  for (const action of actions) action.onPress();
  assert.deepEqual(events, [
    ['search', 'Groceries'], ['Summary', { filter, summaries, searchActive: true }],
    ['TransactionNames', { originRouteKey: 'ledger-1' }],
  ]);
  const [sortSheet] = find(render(), 'TransactionSortSheet');
  assert.ok(sortSheet);
  assert.equal(sortSheet.singleAccount, true);
  sortSheet.onConfirm({ sortBy: 7, direction: 2 });
  assert.deepEqual(events.at(-1), ['sort', { sortBy: 7, direction: 2 }]);
  assert.equal(find(render(), 'SearchActionToolbar')[0].actions[1].label, 'Balance ↓');
  assert.equal(find(render(), 'TransactionSortSheet').length, 0);
  const [filters] = find(render(), 'TransactionScopeView');
  assert.equal(filters.presentation, 'sheet');
  assert.equal(filters.filter, filter);
  filters.onApply({ ...filter, category: 'Food' });
  assert.deepEqual(events.at(-1), ['setParams', { filter: { ...filter, category: 'Food' } }]);
  assert.equal(find(render(), 'TransactionScopeView').length, 0);
});

test('Sort and Summary are unavailable until ledger data loads; Filters and Names remain enabled', () => {
  const [{ actions }] = find(harness(false).render(), 'SearchActionToolbar');
  assert.deepEqual(actions.map(({ disabled }) => Boolean(disabled)), [false, true, true, true, false]);
});

test('applied filter count, empty Edit filters and Reset operate on the active ledger without changing Sort', () => {
  const { render, events, filter } = harness(true, { category: 'Groceries', flow: 'MoneyOut',
    minimumAmount: '100', maximumAmount: '800', sort: { sortBy: 1, direction: 1 } });
  const tree = render();
  const [toolbar] = find(tree, 'SearchActionToolbar');
  assert.equal(toolbar.actions[0].label, 'Filters · 3');
  assert.equal(toolbar.actions[2].disabled, false);
  const [sectionList] = find(tree, 'SectionList');
  assert.equal(sectionList.ListEmptyComponent.type, 'TransactionFilteredEmptyState');
  sectionList.ListEmptyComponent.props.onEditFilters();
  assert.equal(find(render(), 'TransactionScopeView').length, 1);
  find(render(), 'TransactionScopeView')[0].onCancel();
  toolbar.actions[2].onPress();
  const next = events.at(-1)[1].filter;
  assert.equal(draft.transactionFilterActivity(next, '2026-12').total, 0);
  assert.deepEqual(next.sort, filter.sort);
  assert.equal(filter.category, 'Groceries');
  assert.equal(filter.minimumAmount, '100');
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
