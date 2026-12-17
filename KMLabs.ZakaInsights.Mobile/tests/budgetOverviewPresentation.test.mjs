import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { filterBudgetItems, isOtherIncome, isUnallocated } from '../src/features/budgets/viewmodels/budgetWorkspaceData.ts';
import { budgetItemCardPresentation } from '../src/features/budgets/viewmodels/budgetItemCardPresentation.ts';

const source = readFileSync(new URL('../src/features/budgets/presentation/BudgetsOverviewView.tsx', import.meta.url), 'utf8');
const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
const jsx = (type, props) => ({ type, props });
const spacing = { sm: 8, md: 12 };
const budget = { id: 1, month: '2026-10-01', periodStartDate: '2026-09-25', periodEndDate: '2026-10-24' };

function render({ state, selectedBudget = null, workspaceView = 'budgets', search = '', navigation = {} }) {
  const exports = {};
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    react: { useState: (initial) => [initial, () => {}] },
    'react-native': { View: 'View', Text: 'Text', StyleSheet: { create: (value) => value },
      useWindowDimensions: () => ({ width: 360, fontScale: 1 }) },
    '@react-navigation/native': { usePreventRemove: () => {} },
    'kmlabs.components.reactnative': { Pill: 'Pill' },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { spacing, typography: {} },
    useBudgetsOverviewViewModel: { useBudgetsOverviewViewModel: () => ({ state, selectedBudget, workspaceView, search }),
      getBudgetKey: ({ id }) => String(id) },
    budgetWorkspaceData: { budgetAmounts: () => ({ budgeted: 100, remaining: 20 }), filterBudgetItems },
    budgetMutationRules: { canFinalizeBudget: () => false },
    budgetFormatting: { formatCurrency: String, formatLongMonth: () => 'October 2026', formatDayMonth: (value) => value.slice(-2) },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
    budgetStyles: { createBudgetStyles: () => ({}) },
  };
  new Function('require', 'exports', js)((id) => {
    if (Object.hasOwn(modules, id)) return modules[id];
    const last = id.split('/').at(-1);
    return modules[last] ?? { [last]: last };
  }, exports);
  return exports.BudgetsOverviewView({ client: {}, navigation });
}

function find(node, name) {
  if (Array.isArray(node)) return node.flatMap((child) => find(child, name));
  if (!node || typeof node !== 'object') return [];
  return [...(node.type === name ? [node.props] : []), ...find(node.props.children, name)];
}

test('the tab margin precedes the same loading boundary in both loading and loaded states', () => {
  const state = { data: { budgets: [budget], items: [] }, activity: 'idle' };
  for (const model of [{ state: { activity: 'loading' } }, { state, selectedBudget: budget }]) {
    const [tabs, content] = render(model).props.children;
    assert.equal(tabs.props.style.marginBottom, spacing.md);
    assert.equal(tabs.props.children.type, 'BudgetWorkspaceTabs');
    assert.equal(content.type, 'LoadBoundary');
    assert.equal(content.props.state, model.state);
  }
});

test('only a finalised Budget items panel has the compact status, with no repeated status in the period selector', () => {
  const state = { data: { budgets: [budget], items: [] }, activity: 'idle' };
  for (const [isFinalized, workspaceView, expected] of [
    [true, 'budgets', 1], [false, 'budgets', 0], [true, 'breakdown', 0],
  ]) {
    const view = render({ state, selectedBudget: { ...budget, isFinalized }, workspaceView });
    const pills = find(view, 'Pill');
    assert.equal(pills.length, expected);
    if (expected) assert.deepEqual(pills[0], { compact: true, label: 'Finalised', tone: 'neutral' });
    assert.equal(find(view, 'SheetAction')[0].hint, '25 – 24');
    assert.ok(find(view, 'FeedbackNotice').every(({ title }) => !/finali[sz]ed/i.test(title)));
    assert.equal(find(view, 'ActionButton').some(({ label }) => label === 'Add item'), !isFinalized);
  }
});


test('the main list opens managed and regular items in the same Budget item detail route', () => {
  const selectedBudget = { ...budget, isFinalized: false };
  const system = { id: 3, name: 'Other Income', isSystemGenerated: true };
  const rent = { id: 4, name: 'Rent' };
  const component = { id: 5, name: 'Fuel', isComponent: true };
  const state = { data: { budgets: [selectedBudget], items: [system, rent, component] }, activity: 'idle' };
  const calls = [];
  const navigation = { navigate: (...args) => calls.push(args) };
  const view = render({ state, selectedBudget, navigation });
  const rows = find(view, 'BudgetItemListCard');
  assert.deepEqual(rows.map(({ item }) => item), [system, rent]);
  rows[0].onPress();
  assert.deepEqual(calls, [['BudgetItemDetail', { budget: selectedBudget, budgetItem: system }]]);
  assert.ok(!find(view, 'ActionButton').some(({ label }) => label === 'Managed items'));
  const filtered = render({ state, selectedBudget, navigation, search: 'system' });
  assert.deepEqual(find(filtered, 'BudgetItemListCard').map(({ item }) => item), [system]);
});

test('System and Recurring use the same pill, and system rows still show an amount without a target', () => {
  const cardSource = readFileSync(new URL('../src/features/budgets/presentation/components/BudgetItemListCard.tsx', import.meta.url), 'utf8');
  const compiled = ts.transpileModule(cardSource, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const output = {};
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (value) => value } },
    AppThemeProvider: { useAppTheme: () => ({ colors: { feedback: { success: {} } } }) },
    layoutTokens: { spacing, typography: {}, radius: {} },
    budgetWorkspaceData: { isOtherIncome, isUnallocated },
    budgetItemCardPresentation: { budgetItemCardPresentation },
    budgetFormatting: { formatCurrency: String },
  };
  new Function('require', 'exports', compiled)((id) => {
    if (Object.hasOwn(modules, id)) return modules[id];
    const name = id.split('/').at(-1);
    return modules[name] ?? { [name]: name };
  }, output);
  const row = (item) => output.BudgetItemListCard({ item: { amount: 100, spentAmount: 50, transactionCount: 2, ...item }, onPress() {} });
  const sys = row({ name: 'Other Income', isSystemGenerated: true });
  const recurring = row({ name: 'Rent', isRecurring: true });
  const chip = (tree, label) => find(tree, 'View').find(({ children }) => children?.type === 'Text' && children.props.children === label);
  assert.ok(chip(sys, 'System'));
  assert.deepEqual(chip(sys, 'System').style, chip(recurring, 'Recurring').style);
  assert.equal(chip(recurring, 'System'), undefined);
  assert.deepEqual(find(sys, 'FinancialDataRow').map(({ label, value }) => [label, value]), [['Amount', '50']]);
  assert.ok(find(sys, 'Text').some(({ children }) => Array.isArray(children) && children.some((value) => typeof value === 'string' && value.includes('Income outside salary'))));
});
