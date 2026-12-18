import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { budgetAmounts, filterBudgetItems, isOtherIncome, isUnallocated } from '../src/features/budgets/viewmodels/budgetWorkspaceData.ts';
import { isBudgetPeriodReadOnly } from '../src/features/budgets/viewmodels/budgetPeriodRules.ts';
import { budgetItemCardPresentation } from '../src/features/budgets/viewmodels/budgetItemCardPresentation.ts';

const jsx = (type, props) => ({ type, props });
const spacing = { sm: 8, md: 12 };
const budget = { id: 1, month: '2026-10-01', periodStartDate: '2026-09-25', periodEndDate: '2026-10-24',
  amount: 250, availableAmount: 0, payDay: 25, budgetItemCount: 0 };
const colors = { muted: 'muted', softBorder: 'border', feedback: { success: { foreground: 'green' }, warning: { foreground: 'amber' } } };

function loadView(name, overrides = {}) {
  const source = readFileSync(new URL(`../src/features/budgets/presentation/${name}.tsx`, import.meta.url), 'utf8');
  const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const exports = {};
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    react: { useState: (initial) => [initial, () => {}], Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (value) => value },
      useWindowDimensions: () => ({ width: 360, fontScale: 1 }) },
    '@react-navigation/native': { usePreventRemove: () => {} },
    'kmlabs.components.reactnative': { Pill: 'Pill' },
    AppThemeProvider: { useAppTheme: () => ({ colors }) },
    SessionActivity: { useSessionInteraction: () => () => {} },
    layoutTokens: { spacing, typography: {}, radius: {} },
    budgetPeriodRules: { isBudgetPeriodReadOnly },
    budgetWorkspaceData: { budgetAmounts, filterBudgetItems },
    budgetMutationRules: { canFinalizeBudget: () => false },
    budgetFormatting: { formatCurrency: String, formatDate: String, formatLongMonth: () => 'October 2026' },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
    budgetStyles: { createBudgetStyles: () => ({}) },
    ...overrides,
  };
  new Function('require', 'exports', js)((id) => {
    if (Object.hasOwn(modules, id)) return modules[id];
    const last = id.split('/').at(-1);
    if (last === 'useWorkspacePosition') return { useWorkspacePosition: (_, initial) => modules.react.useState(initial) };
    return modules[last] ?? { [last]: last };
  }, exports);
  return exports[name.split('/').at(-1)];
}

function render({ state, selectedBudget = null, workspaceView = 'budgets', search = '', navigation = {} }) {
  const view = loadView('BudgetsOverviewView', {
    useBudgetsOverviewViewModel: { useBudgetsOverviewViewModel: () => ({ state, selectedBudget, workspaceView, search }),
      getBudgetKey: ({ id }) => String(id) },
  });
  return view({ client: {}, navigation });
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

test('the period selector shows exact dates and owns New period and finalised status only in Budget items', () => {
  const renderCard = loadView('components/BudgetPeriodCard');
  const selectedBudget = { ...budget, isFinalized: true };
  const state = { data: { budgets: [selectedBudget], items: [] }, activity: 'idle' };
  const calls = [];
  const navigation = { navigate: (...args) => calls.push(args) };
  const view = render({ state, selectedBudget, navigation });
  const card = renderCard(find(view, 'BudgetPeriodCard')[0]);
  assert.equal(view.props.header.props.titleAction, undefined);
  assert.equal(find(card, 'Pressable')[0].accessibilityLabel, 'Choose budget period, October 2026, 2026-09-25 – 2026-10-24');
  assert.deepEqual(find(card, 'Pill')[0], { compact: true, icon: 'lock', label: 'Finalised', tone: 'purple' });
  assert.deepEqual(find(card, 'BudgetCardMetrics')[0].metrics.map(({ label, value }) => [label, value]),
    [['Budget amount', '250'], ['Pay day', '25']]);
  const buttons = find(card, 'ActionButton');
  assert.deepEqual(buttons.map(({ label }) => label), ['New period']);
  buttons[0].onPress();
  assert.deepEqual(calls, [['BudgetPeriodForm', { budgets: [selectedBudget] }]]);
  assert.ok(!find(view, 'ActionButton').some(({ label }) => ['Add item', 'Period details'].includes(label)));
  assert.equal(find(view, 'BudgetAllocationCard').length, 1);
  const breakdown = render({ state, selectedBudget, workspaceView: 'breakdown' });
  const compact = renderCard(find(breakdown, 'BudgetPeriodCard')[0]);
  assert.equal(find(compact, 'Pressable').length, 1);
  for (const type of ['Pill', 'BudgetCardMetrics', 'ActionButton']) assert.equal(find(compact, type).length, 0);
});

test('only editable periods link to the existing Edit period form, and empty workspace keeps creation', () => {
  const navigation = { navigate: (...args) => calls.push(args) };
  const calls = [];
  for (const [fields, canEdit] of [[{}, true], [{ isCommitted: true }, false], [{ budgetItemCount: 1 }, false]]) {
    const selectedBudget = { ...budget, ...fields };
    const state = { data: { budgets: [selectedBudget], items: [] }, activity: 'idle' };
    const card = find(render({ state, selectedBudget, navigation }), 'BudgetPeriodCard')[0];
    assert.equal(!!card.onEdit, canEdit);
    card.onEdit?.();
  }
  assert.deepEqual(calls, [['BudgetPeriodForm', { budget, budgets: [budget] }]]);
  const empty = render({ state: { data: { budgets: [], items: [] }, activity: 'idle' }, navigation });
  assert.equal(find(empty, 'BudgetPeriodCard').length, 0);
  find(empty, 'LoadBoundary')[0].onEmptyAction();
  assert.deepEqual(calls.at(-1), ['BudgetPeriodForm', { budgets: [] }]);
});

test('allocation summary preserves financial math, with no fabricated percent for a zero base', () => {
  const renderCard = loadView('components/BudgetAllocationCard');
  const items = [{ isSystemGenerated: true, name: 'Unallocated transactions', spentAmount: 20 }];
  const card = renderCard({ budget: { ...budget, availableAmount: 100 }, items });
  assert.deepEqual(find(card, 'BudgetCardMetrics')[0].metrics.map(({ label, value }) => [label, value]),
    [['Budgeted', '150'], ['Remaining', '80'], ['Allocated', '60%']]);
  assert.deepEqual(find(card, 'Text').map(({ children }) => children), ['Unallocated transactions', '20']);
  const zero = renderCard({ budget: { ...budget, amount: 0 }, items: [] });
  assert.equal(find(zero, 'BudgetCardMetrics')[0].metrics[2].value, 'Not available');
});

test('the main list opens managed and regular items in the same Budget item detail route', () => {
  const selectedBudget = { ...budget, isFinalized: false };
  const system = { id: 3, name: 'Other Income', isSystemGenerated: true };
  const rent = { id: 4, name: 'Rent' };
  const component = { id: 5, name: 'Fuel', isComponent: true };
  const unallocated = { id: 6, name: 'Unallocated transactions', isSystemGenerated: true };
  const state = { data: { budgets: [selectedBudget], items: [unallocated, system, rent, component] }, activity: 'idle' };
  const calls = [];
  const navigation = { navigate: (...args) => calls.push(args) };
  const view = render({ state, selectedBudget, navigation });
  const rows = find(view, 'BudgetItemListCard');
  assert.deepEqual(rows.map(({ item }) => item), [rent, system, unallocated]);
  rows[1].onPress();
  assert.deepEqual(calls, [['BudgetItemDetail', { budget: selectedBudget, budgetItem: system }]]);
  assert.ok(!find(view, 'ActionButton').some(({ label }) => label === 'Managed items'));
  const filtered = render({ state, selectedBudget, navigation, search: 'system' });
  assert.deepEqual(find(filtered, 'BudgetItemListCard').map(({ item }) => item), [system, unallocated]);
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
  assert.ok(find(sys, 'Text').some(({ children }) => children === 'Income outside salary'));
});
