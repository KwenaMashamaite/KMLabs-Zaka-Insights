import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const jsx = (type, props) => ({ type, props });
const native = { View: 'View', Text: 'Text', StyleSheet: { create: (value) => value } };
const spacing = { xs: 4, sm: 8, md: 12, screen: 20 };
const theme = { colors: { informationText: 'info' } };
function load(path, additions) {
  const source = readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');
  const { outputText } = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } });
  const imports = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': native, AppThemeProvider: { useAppTheme: () => theme },
    layoutTokens: { spacing, typography: {} }, ...additions,
  };
  const exports = {};
  new Function('require', 'exports', outputText)((id) => {
    if (Object.hasOwn(imports, id)) return imports[id];
    const name = id.split('/').at(-1);
    if (name === 'useWorkspacePosition') return { useWorkspacePosition: (_, initial) => imports.react.useState(initial) };
    return imports[name] ?? { [name]: name };
  }, exports);
  return exports;
}

const budget = { month: '2026-10-01', periodStartDate: '2026-09-25', periodEndDate: '2026-10-24', isFinalized: true };
const item = { name: 'Car Ownership', icon: 'car', fromDate: '2026-10-01', toDate: null, isRecurring: true };
const dates = { '2026-09-25': '25 Sept', '2026-10-01': '1 Oct', '2026-10-24': '24 Oct' };
function itemDetail(panel, detailView = 'transactions') {
  let slot = 0;
  const { BudgetItemDetailView } = load('features/budgets/presentation/BudgetItemDetailView.tsx', {
    '@react-navigation/native': { usePreventRemove() {} },
    react: { useState: (value) => [slot++ === 3 ? panel : value, () => {}], useEffect() {} },
    useRecordBack: { useRecordBack: () => () => {} },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
    budgetStyles: { createBudgetStyles: () => ({}) },
    BudgetItemRelationshipsView: { BudgetItemRelationshipsContent: 'BudgetItemRelationshipsContent' },
    BudgetRecurringHistoryView: { BudgetRecurringHistoryContent: 'BudgetRecurringHistoryContent' },
    budgetFormatting: { formatLongMonth: () => 'October 2026', formatDayMonth: (value) => dates[value] },
    useBudgetItemDetailsViewModel: { useBudgetItemDetailsViewModel: () => ({
      data: { item, budget }, state: { data: { item }, activity: 'idle' }, transactions: { data: [], activity: 'idle' }, detailView,
      series: { count: 0, breakdown: [], total: 0 }, composition: { points: [], count: 0, total: 0 },
    }) },
  });
  return BudgetItemDetailView({ budget, budgetItem: item, navigation: {}, client: {} });
}

test('only Overview shows the budget period card above the spending summary, on every subtab', () => {
  const label = 'October 2026 · 1 Oct – 24 Oct';
  for (const tab of ['transactions', 'daily', 'breakdown']) {
    const screen = itemDetail('overview', tab);
    const [sections, overview] = screen.props.children[0].props.children;
    assert.equal(sections.type, 'PanelTabs');
    const [periodCard, summary] = overview.props.children;
    assert.equal(periodCard.type, 'Panel');
    assert.equal(periodCard.props.style.paddingVertical, spacing.sm);
    assert.equal(periodCard.props.children.props.children, label);
    assert.equal(periodCard.props.children.props.accessibilityLabel, 'Budget period: ' + label);
    assert.equal(summary.type.name, 'ItemSummary');
    assert.equal(screen.props.header.props.subtitle, undefined);
  }
  const rules = itemDetail('rules');
  const rulesContent = rules.props.children[0].props.children[1];
  assert.equal(rulesContent.type, 'LoadBoundary');
  assert.equal(rulesContent.props.children.type, 'BudgetItemRelationshipsContent');
  assert.equal(rules.props.header.props.subtitle, undefined);
  const history = itemDetail('history');
  const historyScreen = history.props.renderWorkspace('history content');
  assert.equal(historyScreen.props.children[0].props.children[1], 'history content');
  assert.equal(historyScreen.props.header.props.subtitle, undefined);
});

test('the budget icon is rendered before the shared title, with Back still below', () => {
  const { ScreenHeader } = load('shared/components/ScreenHeader.tsx', {
    'kmlabs.components.reactnative': { ScreenHeader: 'SharedHeader', ScreenHeading: 'ScreenHeading', BackLink: 'BackLink' },
  });
  const props = itemDetail('overview').props.header.props;
  assert.equal(props.titleAction, undefined);
  assert.equal(props.titleLeading.type, 'BudgetItemIcon');
  assert.equal(props.titleLeading.props.icon, 'car');
  const [heading, navigation] = ScreenHeader(props).props.children;
  const [eyebrow, row] = heading.props.children;
  assert.equal(eyebrow.props.children, 'Budgets');
  assert.equal(row.props.style.flexDirection, 'row');
  const [icon, copy] = row.props.children;
  assert.equal(icon, props.titleLeading);
  assert.equal(copy.props.children.type, 'ScreenHeading');
  assert.equal(copy.props.children.props.title, 'Car Ownership');
  assert.equal(navigation.props.children[0].type, 'BackLink');
});
