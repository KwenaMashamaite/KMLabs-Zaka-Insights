import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import './support/typescript.mjs';

const { budgetPeriodHealth } = await import('../src/features/budgets/viewmodels/budgetPeriodHealth.ts');
const jsx = (type, props) => ({ type, props });
const style = { create: (rules) => rules };
const colors = { text: 'text', muted: 'muted', softBorder: 'border', feedback: {
  error: { foreground: 'red', surface: 'red surface' }, success: { foreground: 'green', surface: 'green surface' },
  info: { foreground: 'info', surface: 'info surface' },
} };

function load(name, overrides = {}) {
  const code = readFileSync(new URL('../src/features/budgets/presentation/' + name + '.tsx', import.meta.url), 'utf8');
  const module = { exports: {} };
  const js = ts.transpileModule(code, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const imports = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    react: { useState: (value) => [value, () => {}] },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: style,
      useWindowDimensions: () => ({ width: 410, fontScale: 1 }) },
    'react-native-svg': { __esModule: true, default: 'Svg', Path: 'Path' },
    AppThemeProvider: { useAppTheme: () => ({ colors }) },
    SessionActivity: { useSessionInteraction: () => () => {} },
    layoutTokens: { typography: {}, spacing: {}, radius: {} },
    budgetPeriodHealth: { budgetPeriodHealth },
    budgetFormatting: { formatCurrency: (value) => 'R' + value },
    BudgetHealthSummary: { BudgetHealthSummary: 'Summary', formatHealthMoney: (cents) => 'R' + cents / 100 },
    ...overrides,
  };
  new Function('require', 'module', 'exports', js)((id) => {
    const n = id.split('/').at(-1);
    if (n === 'useWorkspacePosition') return { useWorkspacePosition: (_, initial) => imports.react.useState(initial) };
    return imports[id] ?? imports[n] ?? { [n]: n };
  }, module, module.exports);
  return module.exports[name.split('/').at(-1)];
}

function find(node, name) {
  if (Array.isArray(node)) return node.flatMap((n) => find(n, name));
  if (!node || typeof node !== 'object') return [];
  if (typeof node.type === 'function') return find(node.type(node.props), name);
  return [...(node.type === name ? [node.props] : []), ...find(node.props.children, name)];
}

const items = [
  { id: 1, name: 'Debt', icon: 'loan', amount: 30, spentAmount: 65 },
  { id: 2, name: 'Food', icon: 'groceries', amount: 100, spentAmount: 75 },
];
const text = (tree) => find(tree, 'Text').map(({ children }) => children).flat();

test('Budget workspace includes the new Health tab and its pulse icon', () => {
  const tabs = load('components/BudgetWorkspaceTabs')({ active: 'health', onChange() {} });
  assert.deepEqual(tabs.props.options.map(({ value }) => value), ['budgets', 'breakdown', 'health']);
  assert.equal(tabs.props.value, 'health');
  assert.equal(tabs.props.options[2].renderIcon('ink', 20).type, 'Svg');
});

test('Health impact toggles the visible list and keeps the period totals', () => {
  let side;
  const render = load('components/BudgetHealthView', { react: { useState: () => [side, (value) => { side = value; }] } });
  assert.match(find(render({ items: [] }), 'FeedbackNotice')[0].title, /No budget health/);
  const over = render({ items });
  assert.equal(find(over, 'SegmentedTabs')[0].value, 'over');
  assert.ok(text(over).includes('Debt'));
  assert.ok(!text(over).includes('Food'));
  find(over, 'SegmentedTabs')[0].onChange('under');
  const under = render({ items });
  assert.ok(text(under).includes('Food'));
  assert.ok(!text(under).includes('Debt'));
  assert.deepEqual(find(under, 'Summary')[0].health, find(over, 'Summary')[0].health);
});

test('summary info opens the exact equation and retains only standard sheet dismissal', () => {
  let open = false;
  const render = load('components/BudgetHealthSummary', { react: { useState: () => [open, (value) => { open = value; }] } });
  const health = budgetPeriodHealth(items);
  const root = render({ health });
  assert.ok(text(root).includes('Over budget by'));
  assert.ok(text(root).includes('R10'));
  assert.equal(find(root, 'BottomSheet').length, 0);
  find(root, 'Pressable')[0].onPress();
  const sheet = find(render({ health }), 'BottomSheet')[0];
  assert.equal(sheet.title, 'How the totals balance out');
  assert.equal(sheet.footer, undefined);
  const equation = text(sheet.children);
  for (const value of ['R35', 'R-25', 'R10']) assert.ok(equation.includes(value));
  sheet.onClose();
  assert.equal(find(render({ health }), 'BottomSheet').length, 0);
});

test('Health renders its own period selector and only the selected period data', () => {
  const budget = { id: 7, month: '2026-10-01', periodStartDate: '2026-09-25', periodEndDate: '2026-10-24' };
  const state = { data: { budgets: [budget], items: [...items, { id: 3, isComponent: true }] }, activity: 'idle' };
  const render = load('BudgetsOverviewView', {
    '@react-navigation/native': { usePreventRemove() {} },
    useBudgetsOverviewViewModel: { useBudgetsOverviewViewModel: () => ({ state, selectedBudget: budget, workspaceView: 'health' }),
      getBudgetKey: () => '7:2026-10' },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
    budgetMutationRules: { canFinalizeBudget: () => false },
    budgetWorkspaceData: { budgetAmounts: () => ({}), filterBudgetItems: () => [] },
    budgetStyles: { createBudgetStyles: () => ({}) },
    BudgetHealthView: { BudgetHealthView: 'BudgetHealthView' },
  });
  const root = render({ client: {}, navigation: {} });
  assert.deepEqual(find(root, 'BudgetHealthView')[0].items, items);
  assert.equal(find(root, 'BudgetBreakdownView').length, 0);
  assert.equal(find(root, 'BudgetAllocationCard').length, 0);
  assert.equal(find(root, 'BudgetPeriodCard')[0].inline, true);
  assert.equal(find(root, 'BudgetPeriodSheet')[0].selected, '7:2026-10');

  let changed = false;
  const renderPeriod = load('components/BudgetPeriodCard', {
    'kmlabs.components.reactnative': { Pill: 'Pill' },
    budgetFormatting: { formatDate: String, formatShortDate: String, formatLongMonth: () => 'October 2026' },
  });
  const inline = renderPeriod({ budget, inline: true, onChoose: () => { changed = true; }, disabled: false, expanded: false });
  assert.equal(inline.type, 'Pressable');
  assert.match(inline.props.accessibilityLabel, /October 2026, 2026-09-25 – 2026-10-24/);
  assert.equal(find(inline, 'ActionButton').length, 0);
  inline.props.onPress();
  assert.ok(changed);
});
