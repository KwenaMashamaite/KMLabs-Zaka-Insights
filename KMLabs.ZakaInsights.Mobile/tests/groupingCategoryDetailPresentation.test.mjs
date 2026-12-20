import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import { groupedCategorySpending, groupingRuleSources } from '../src/features/transactions/viewmodels/groupingCategoryDetailPresentation.ts';
import { groupingMatchNames } from '../src/features/transactions/viewmodels/groupingCategoryDraft.ts';
import { formatMoney } from '../src/features/transactions/viewmodels/transactionFormatting.ts';

const local = { id: 11, provider: 'Capitec', category: 'Fuel', name: null };
const tracking = { id: 12, provider: 'Discovery', name: 'Tracking', category: null, descriptionMatchType: 2, descriptionValue: 'Tracker' };
const excluded = { id: 13, provider: 'Discovery', category: 'Coffee shops', isExcluded: true };
const included = { id: 20, name: 'Transport', icon: 'transport', rules: [tracking] };
const blocked = { id: 30, name: 'Coffee shops', icon: 'coffee', rules: [{ ...excluded, isExcluded: false }] };
const root = { id: 1, name: 'Running costs', icon: 'vehicle', rules: [local], components: [
  { categoryId: 20, name: included.name, isExcluded: false },
  { categoryId: 30, name: blocked.name, isExcluded: true },
] };
const rules = [excluded, tracking, local];

test('effective rule sources use owner IDs and server exclusions, not guesses based on names', () => {
  const unknown = { ...tracking, id: 200, isExcluded: true };
  const source = groupingRuleSources(root, [included, blocked], [unknown, ...rules]);
  assert.deepEqual(source.map(({ rule, origin }) => [rule.id, origin]), [
    [11, undefined], [12, 'From Transport'], [13, 'Excluded by Coffee shops'], [200, 'Excluded'],
  ]);
});

test('grouped spending preserves individual charges, masks account references and never exposes a renamed original', () => {
  const common = { provider: 'Discovery', accountNumber: '1234567890', category: 'Debit order', moneyOut: -100 };
  const spending = groupedCategorySpending([
    { ...common, id: 1, description: 'Tracker 1234567 · 234567_01' },
    { ...common, id: 2, description: 'Tracker 2345678 · 234567_02' },
    { ...common, id: 3, description: 'Private original', nameOverride: 'Renamed', moneyOut: -50, cardReference: '9574 8876' },
    { ...common, id: 4, description: 'Income', moneyIn: 400, moneyOut: null },
    { ...common, id: 5, description: 'Fee only', fee: 10, moneyOut: null },
  ]);
  assert.equal(spending.total, 250);
  assert.deepEqual(spending.items.map((item) => [item.name, item.detail, item.cardLabel, item.percentage]), [
    ['Tracker · Debit order', '1234567 · 234567_01', 'Card 7890', 0.4],
    ['Tracker · Debit order', '2345678 · 234567_02', 'Card 7890', 0.4],
    ['Renamed', undefined, 'Card 8876', 0.2],
  ]);
  assert.equal(new Set(spending.items.map((item) => item.key)).size, 3);
});

const component = (name, mocks) => {
  const source = readFileSync(new URL('../src/features/transactions/presentation/components/' + name + '.tsx', import.meta.url), 'utf8');
  const { outputText, diagnostics } = ts.transpileModule(source, {
    fileName: name + '.tsx', reportDiagnostics: true,
    compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ESNext, jsx: ts.JsxEmit.ReactJSX },
  });
  assert.deepEqual(diagnostics, []);
  const element = (type, props) => ({ type, props });
  const modules = {
    'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
    'react-native': { View: 'View', Pressable: 'Pressable', Text: 'Text', StyleSheet: { create: (styles) => styles } },
    'react-native-svg': { default: 'Svg', Circle: 'Circle', Path: 'Path' },
    react: { useMemo: (fn) => fn() },
    'kmlabs.components.reactnative': { Icon: 'Icon' },
    Panel: { Panel: 'Panel' }, ChartTrack: { ChartTrack: 'ChartTrack' },
    BankProviderIcon: { BankProviderIcon: 'BankProviderIcon' },
    TransactionCategoryBadge: { TransactionCategoryArtwork: 'Artwork' },
    bankProviderPresentation: { bankProviderPresentation: (provider) => ({ label: provider + ' Bank' }) },
    SessionActivity: { useSessionInteraction: () => () => {} },
    layoutTokens: { radius: {}, spacing: {}, typography: {} },
    groupingCategoryDraft: { groupingMatchNames }, groupingCategoryDetailPresentation: { groupingRuleSources },
    transactionFormatting: { formatMoney },
    ...mocks,
  };
  const exports = {};
  new Function('require', 'exports', outputText)((path) => modules[path] ?? modules[path.split('/').at(-1)], exports);
  return exports[name];
};

function nodes(value) {
  if (Array.isArray(value)) return value.flatMap(nodes);
  return value?.props ? [value, ...nodes(value.props.children)] : [];
}

for (const themeMode of ['light', 'dark']) {
  const theme = { AppThemeProvider: { useAppTheme: () => ({ themeMode, colors: getAppColors(themeMode) }) } };
  test(themeMode + ' setup links each related group and expands only its inline rules', () => {
    const Setup = component('GroupingCategorySetup', theme);
    const destinations = [];
    let expanded = false;
    const render = () => nodes(Setup({ group: root, groups: [included, blocked], rules, expanded,
      onToggleRules: () => { expanded = !expanded; }, onOpenGroup: (id) => destinations.push(id) }));
    const text = (tree, label) => tree.some((item) => item.props.children === label);
    const find = (tree, label) => tree.find((item) => item.props.accessibilityLabel === label);
    let tree = render();
    assert.ok(text(tree, 'Included groups') && text(tree, 'Excluded groups'));
    assert.equal(text(tree, 'Tracking'), false);
    const accordion = find(tree, 'Matching rules, 3');
    assert.equal(accordion.props.accessibilityState.expanded, false);
    accordion.props.onPress();
    tree = render();
    assert.equal(find(tree, 'Matching rules, 3').props.accessibilityState.expanded, true);
    for (const label of ['Tracking', 'Description contains “Tracker”', '•  From Transport', '•  Excluded by Coffee shops']) {
      assert.ok(text(tree, label), label);
    }
    find(tree, 'View Transport').props.onPress();
    find(tree, 'View Coffee shops').props.onPress();
    assert.deepEqual(destinations, [20, 30]);
    const direct = nodes(Setup({ group: { ...root, components: [] }, groups: [], rules: [local], expanded: true }));
    assert.ok(!text(direct, 'Included groups') && !text(direct, 'Excluded groups'));
    assert.ok(text(direct, 'Fuel'));
  });

  test(themeMode + ' grouped bars and donut show the same individual spending rows and money-out total', () => {
    const Chart = component('CategorySpendingBreakdown', theme);
    const items = [{ key: 'one', name: 'Fuel', detail: 'Reference 1', provider: 'Capitec', amount: 60, percentage: 0.75 },
      { key: 'two', name: 'Fuel', detail: 'Reference 2', provider: 'Discovery', amount: 20, percentage: 0.25 }];
    const render = (mode) => nodes(Chart({ items, total: 80, totalLabel: 'Money out', mode, onModeChange() {} }));
    const bars = render('bars');
    const donut = render('pie');
    assert.deepEqual(bars.filter(({ type }) => type === 'ChartTrack').map(({ props }) => props.percent), [75, 25]);
    assert.equal(donut.filter(({ type }) => type === 'Circle').length, 2);
    for (const tree of [bars, donut]) for (const label of ['Reference 1', 'Reference 2', formatMoney(60), formatMoney(20)]) {
      assert.ok(tree.some(({ props }) => props.children === label), label);
    }
    assert.ok(donut.some(({ props }) => props.children === 'Money out'));
    assert.ok(donut.some(({ props }) => props.children === formatMoney(80)));
  });
}

test('Actions belong to the page summary rather than the header, and the existing transaction tab is retained', () => {
  const source = readFileSync(new URL('../src/features/transactions/presentation/screens/GroupingCategoryDetailView.tsx', import.meta.url), 'utf8');
  assert.doesNotMatch(source, /titleAction=|<ScreenHeader[\s\S]*?label="Actions"[\s\S]*?onBack=/);
  assert.match(source, /<Panel variant="selected" style=\{styles.summaryCard\}>[\s\S]*?<ActionButton label="Actions"/);
  assert.match(source, /<LedgerTransactionRow/);
  assert.match(source, /groupChart/);
});

test('grouped category details omit date bounds only for the all-time view', async () => {
  const source = readFileSync(new URL('../src/features/transactions/viewmodels/useGroupingCategoryDetail.ts', import.meta.url), 'utf8');
  const { outputText } = ts.transpileModule(source, {
    compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ESNext },
  });
  const formatting = await import('../src/features/transactions/viewmodels/transactionFormatting.ts');
  const imports = {
    react: { useCallback: (fn) => fn },
    useLoadBoundary: { useLoadBoundary: (_key, load) => load },
    transactionFormatting: formatting,
  };
  const exports = {};
  new Function('require', 'exports', outputText)((path) => imports[path] ?? imports[path.split('/').at(-1)], exports);
  const requested = [];
  const client = {
    getCategories: async () => [root],
    getGroupingCategoryRules: async () => rules,
    queryGroupingCategory: async (id, filter) => { requested.push([id, filter]); return { transactions: [], summaries: [] }; },
  };
  const signal = new AbortController().signal;
  await exports.useGroupingCategoryDetail(client, root.id, 'all')(signal);
  await exports.useGroupingCategoryDetail(client, root.id, '2025-12')(signal);
  assert.deepEqual(requested, [
    [root.id, { fromDate: null, toDate: null, sort: { sortBy: 1, direction: 2 } }],
    [root.id, { fromDate: formatting.monthStart('2025-12'), toDate: formatting.monthEnd('2025-12'), sort: { sortBy: 1, direction: 2 } }],
  ]);
});
