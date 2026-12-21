import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { dirname, resolve } from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';

const require = createRequire(import.meta.url);
const ts = require('typescript');
const root = fileURLToPath(new URL('../src', import.meta.url));
const feature = 'features/transactions/';
const screens = feature + 'presentation/screens/';
const components = feature + 'presentation/components/';
const token = new Proxy({}, { get: () => 12 });
const jsx = (type, props) => ({ type, props });
const money = (n) => Math.round(n * 100);
const summaries = [
  { name: 'IN', total: 300, items: [{ name: 'Salary', amount: 300 }] },
  { name: 'OUT', total: -100, items: [{ name: 'Rent', amount: -80 }, { name: 'Food', amount: -15 }, { name: 'Fuel', amount: -5 },
    { name: 'Other', amount: -0.02 }] },
  { name: 'FEES', total: -2, items: [{ name: 'Fees', amount: -2 }] },
];
const tx = (date, moneyIn, moneyOut, fee = 0) => ({
  date, moneyIn, moneyOut, fee, provider: 'Bank A', accountNumber: '1234', id: 1,
});
const rows = [tx('2026-11-03', 100, 40), tx('2026-12-02', 200, 20), tx('2026-12-06', 0, 40, 2)];
const baseFilter = { month: '2026-12', providers: [], accountNumbers: [], category: '', description: '', minimumAmount: '', maximumAmount: '' };
const colors = new Proxy({ feedback: { info: { border: 'gold' }, success: { foreground: 'mint' } } }, { get: (obj, key) => obj[key] ?? key });

function harness({ data = { summaries, transactions: rows }, themeMode = 'dark', realCards = false, failure } = {}) {
  const values = [];
  const events = [];
  let next = 0;
  const cache = new Map();
  const react = {
    useState(initial) {
      const index = next++;
      if (!(index in values)) values[index] = typeof initial === 'function' ? initial() : initial;
      return [values[index], (value) => { values[index] = typeof value === 'function' ? value(values[index]) : value; }];
    },
    useMemo: (get) => get(), useCallback: (f) => f,
  };
  const named = (id, names) => Object.fromEntries(names.map((n) => [n, n]));
  const mocked = {
    AppThemeProvider: { useAppTheme: () => ({ colors, themeMode }) },
    layoutTokens: { radius: token, spacing: token, typography: token },
    SessionActivity: { useSessionInteraction: () => () => events.push('interaction') },
    CategoryIconPreferences: { useCategoryIconPreferences: () => ({ iconFor: (name) => name === 'Rent' ? 'rent' : undefined }) },
    TransactionCategoryBadge: { TransactionCategoryArtwork: 'TransactionCategoryArtwork' },
    useLoadBoundary: { useLoadBoundary: (_key, loader) => ({ activity: 'idle', data, failure, refresh: () => loader(new AbortController().signal) }) },
    useLoadRefreshControl: { useLoadRefreshControl: (_activity, refresh) => refresh },
    loadTransactionLedger: { loadTransactionLedger: (_client, filter) => events.push(filter) },
    LedgerSummaryCards: { LedgerFlowCard: 'LedgerFlowCard', LedgerCategoryCard: 'LedgerCategoryCard' },
    ...Object.fromEntries(['Panel', 'ActionButton', 'AppArtwork', 'Screen', 'ScreenHeader', 'BottomSheet', 'SelectionMark', 'EmptyState', 'LoadBoundary',
      'LedgerGraph', 'LedgerTrendPlot', 'ChartTrack', 'ChartLegend', 'ChartValuesDisclosure'].map((n) => [n, named(n, [n])])),
  };
  if (realCards) for (const name of ['LedgerSummaryCards', 'LedgerGraph', 'ChartValuesDisclosure']) delete mocked[name];
  function load(file) {
    if (cache.has(file)) return cache.get(file);
    const r = ts.transpileModule(readFileSync(file, 'utf8'), {
      compilerOptions: { jsx: ts.JsxEmit.ReactJSX, module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 },
    });
    const module = { exports: {} };
    new Function('require', 'module', 'exports', r.outputText)((name) => {
      if (name === 'react') return react;
      if (name === 'react/jsx-runtime') return { jsx, jsxs: jsx, Fragment: 'Fragment' };
      if (name === 'react-native') return {
        ...named(name, ['Text', 'View', 'Pressable', 'ScrollView']),
        StyleSheet: { create: (styles) => styles, hairlineWidth: 1 },
        useWindowDimensions: () => ({ fontScale: 1, width: 360 }),
        BackHandler: { addEventListener: (_event, handler) => ({ remove() {}, handler }) },
      };
      if (name === '@react-navigation/native') return { useFocusEffect() {} };
      if (name === 'react-native-svg') return { __esModule: true, default: 'Svg', Path: 'Path' };
      if (name === 'kmlabs.components.reactnative') return named(name, ['Icon', 'InformationHelp']);
      if (!name.startsWith('.')) throw Error('Unmocked package ' + name);
      const base = resolve(dirname(file), name);
      const leaf = name.split('/').at(-1);
      if (mocked[leaf]) return mocked[leaf];
      const target = [base + '.ts', base + '.tsx'].find(existsSync);
      if (!target) throw Error('Cannot load ' + base);
      return load(target);
    }, module, module.exports);
    cache.set(file, module.exports);
    return module.exports;
  }
  return { events, load: (path) => load(resolve(root, path)), render: (fn, props) => { next = 0; return fn(props); } };
}
function find(tree, predicate) {
  if (Array.isArray(tree)) return tree.flatMap((node) => find(node, predicate));
  if (typeof tree !== 'object' || !tree) return [];
  return [...(predicate(tree) ? [tree] : []), ...find(tree.props?.children, predicate)];
}
const byType = (tree, type) => find(tree, (node) => node.type === type);
const byLabel = (tree, value) => find(tree, (node) => node.props?.accessibilityLabel === value)[0];
const displayText = (tree) => find(tree, (node) => node.type === 'Text').map(({ props }) => [props.children].flat().join('')).join(' ');

test('summary starts with totals and three spending categories; the shortcut opens all categories and Back returns to the overview', () => {
  const h = harness();
  const { TransactionLedgerSummaryView } = h.load(screens + 'TransactionLedgerSummaryView.tsx');
  const render = () => h.render(TransactionLedgerSummaryView, { filter: baseFilter, client: {}, summaries, navigation: { goBack: () => h.events.push('back') } });
  let tree = render();
  assert.equal(tree.props.header.props.title, 'Summary');
  assert.equal(byType(tree, 'LedgerFlowCard')[0].props.compact, true);
  const preview = byType(tree, 'LedgerCategoryCard')[0];
  assert.deepEqual(preview.props.points.map(({ label }) => label), ['Rent', 'Food', 'Fuel']);
  preview.props.onViewAll();
  tree = render();
  assert.equal(tree.props.header.props.title, 'Transaction insights');
  assert.equal(byType(tree, 'LedgerCategoryCard')[0].props.points.length, 4);
  tree.props.header.props.onBack();
  assert.equal(render().props.header.props.title, 'Summary');
  render().props.header.props.onBack();
  assert.equal(h.events.at(-1), 'back');
});

test('all nine illustrated graph choices are radio options and closing the sheet does not alter the selected graph', () => {
  const h = harness();
  const { TransactionLedgerSummaryView } = h.load(screens + 'TransactionLedgerSummaryView.tsx');
  const render = () => h.render(TransactionLedgerSummaryView, {
    filter: { ...baseFilter, fromDate: '2026-11-01', toDate: '2026-12-31' }, client: {}, searchActive: true, summaries, navigation: {},
  });
  byLabel(render(), 'Choose a graph').props.onPress();
  let tree = render();
  const sheet = byType(tree, 'BottomSheet')[0];
  const options = find(sheet, ({ props }) => props.accessibilityRole === 'radio');
  assert.equal(options.length, 9);
  assert.equal(new Set(options.map((node) => byType(node, 'AppArtwork')[0].props.name)).size, 9);
  const modes = ['Cash flow', 'Money in by category', 'Money out by category', 'Fees by category', 'Net movement',
    'Daily spend', 'Comparable balance', 'Transaction volume', 'Average transaction value'];
  assert.deepEqual(options.map(({ props }) => props.accessibilityLabel), modes);
  const expected = ['LedgerGraph', 'LedgerCategoryCard', 'LedgerCategoryCard', 'LedgerCategoryCard', 'LedgerGraph',
    'LedgerGraph', undefined, 'LedgerGraph', 'LedgerGraph'];
  for (const [index, label] of modes.entries()) {
    if (!byType(tree, 'BottomSheet').length) {
      find(tree, ({ props }) => props.accessibilityLabel?.startsWith('Choose a graph'))[0].props.onPress();
      tree = render();
    }
    byLabel(tree, label).props.onPress();
    tree = render();
    assert.equal(byType(tree, 'BottomSheet').length, 0);
    assert.match(displayText(tree), /Description search applies to the ledger list/);
    if (expected[index]) assert.ok(byType(tree, expected[index]).length, label);
    else assert.match(displayText(tree), /No comparable balances/);
  }
  byLabel(tree, 'Choose a graph, Average transaction value').props.onPress();
  tree = render();
  assert.equal(byLabel(tree, 'Average transaction value').props.accessibilityState.checked, true);
  byType(tree, 'BottomSheet')[0].props.onClose();
  assert.ok(byLabel(render(), 'Choose a graph, Average transaction value'));
  render().props.refreshControl();
  assert.equal(h.events.at(-1).fromDate, '2026-11-01');
});

test('single-month cash flow uses the breakdown card and reports fees separately', () => {
  const h = harness();
  const { TransactionLedgerSummaryView } = h.load(screens + 'TransactionLedgerSummaryView.tsx');
  const render = () => h.render(TransactionLedgerSummaryView, { filter: baseFilter, summaries, client: {}, navigation: {} });
  byLabel(render(), 'Choose a graph').props.onPress();
  byLabel(render(), 'Cash flow').props.onPress();
  const card = byType(render(), 'LedgerFlowCard')[0];
  assert.equal(card.props.compact, false);
  assert.equal(card.props.summaries[2].total, -2);
});

test('graph values are collapsed inside the graph Panel and Line/Bars only appears on supported charts', () => {
  for (const themeMode of ['light', 'dark']) {
    const h = harness({ realCards: true, themeMode });
    const { LedgerGraph } = h.load(components + 'LedgerGraph.tsx');
    const { ChartValuesDisclosure } = h.load('shared/charts/ChartValuesDisclosure.tsx');
    const points = [{ label: '2026-11', values: [-7] }, { label: '2026-12', values: [120] }];
    let nextMode;
    const render = (kind, display = 'line') => h.render(LedgerGraph, { kind, display, points, onDisplay: (value) => { nextMode = value; } });
    let graph = render('net');
    assert.equal(graph.type, 'Panel');
    const [disclosure] = byType(graph, ChartValuesDisclosure);
    assert.equal(disclosure.props.expanded, false);
    assert.equal(disclosure.props.title, 'Chart values');
    disclosure.props.onToggle();
    graph = render('net');
    assert.equal(byType(graph, ChartValuesDisclosure)[0].props.expanded, true);
    assert.match(displayText(graph), /Nov 2026.*−R/);
    assert.equal(byType(graph, 'LedgerTrendPlot')[0].props.signed, true);
    byLabel(graph, 'Bars').props.onPress();
    assert.equal(nextMode, 'bar');
    assert.equal(byType(render('net', 'bar'), 'LedgerTrendPlot')[0].props.line, false);
    assert.equal(byLabel(render('volume'), 'Bars'), undefined);
    assert.equal(byLabel(render('average'), 'Bars'), undefined);
    const disclosureTree = h.render(ChartValuesDisclosure, byType(graph, ChartValuesDisclosure)[0].props);
    assert.equal(byLabel(disclosureTree, 'Chart values').props.accessibilityState.expanded, true);
    assert.equal(byType(disclosureTree, 'Icon')[0].props.name, 'list');
  }
});

test('the summary uses scoped totals, signed net movement, shares of the full total, and the highest daily point', () => {
  const h = harness({ realCards: true });
  const { LedgerFlowCard, LedgerCategoryCard } = h.load(components + 'LedgerSummaryCards.tsx');
  const { categoryShare, featuredGraphPoint, summaryTotals } = h.load(feature + 'viewmodels/transactionSummaryPresentation.ts');
  assert.deepEqual(summaryTotals(summaries), { income: 300, spending: 100, fees: 2, net: 200 });
  assert.deepEqual(summaryTotals([]), { income: null, spending: null, fees: null, net: null });
  assert.match(categoryShare(0.02, 100).label, /^<0[,.]1/);
  assert.equal(categoryShare(15, 0), null);
  assert.equal(money(categoryShare(15, 100).percent), 1500);
  const points = [{ label: '2026-12-02', values: [10] }, { label: '2026-12-06', values: [3] }];
  assert.equal(featuredGraphPoint('daily', points)?.label, '2026-12-02');
  const preview = h.render(LedgerCategoryCard, { kind: 'spending', points: [{ label: 'Rent', values: [-80] }], total: 100, onViewAll() {} });
  assert.equal(byType(preview, 'ChartTrack')[0].props.percent, 80);
  assert.equal(byType(preview, 'TransactionCategoryArtwork')[0].props.icon, 'rent');
  assert.match(displayText(h.render(LedgerFlowCard, { summaries, compact: false })), /Net movement.*\+R.*Fees/);
});
