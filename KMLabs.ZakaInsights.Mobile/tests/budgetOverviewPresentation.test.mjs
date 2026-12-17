import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const source = readFileSync(new URL('../src/features/budgets/presentation/BudgetsOverviewView.tsx', import.meta.url), 'utf8');
const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
const jsx = (type, props) => ({ type, props });
const spacing = { sm: 8, md: 12 };
const budget = { id: 1, month: '2026-10-01', periodStartDate: '2026-09-25', periodEndDate: '2026-10-24' };

function render({ state, selectedBudget = null, workspaceView = 'budgets' }) {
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
    useBudgetsOverviewViewModel: { useBudgetsOverviewViewModel: () => ({ state, selectedBudget, workspaceView, search: '' }),
      getBudgetKey: ({ id }) => String(id) },
    budgetWorkspaceData: { budgetAmounts: () => ({ budgeted: 100, remaining: 20 }), filterBudgetItems: (items) => items },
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
  return exports.BudgetsOverviewView({ client: {}, navigation: {} });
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
