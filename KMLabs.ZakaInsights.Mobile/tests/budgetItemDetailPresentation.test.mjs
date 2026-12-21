import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const jsx = (type, props) => ({ type, props });
const native = { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (value) => value } };
const spacing = { xs: 4, sm: 8, md: 12, screen: 20 };
const theme = { colors: { informationText: 'info', muted: 'muted', positive: 'green', error: 'red', text: 'text' } };
function load(path, additions) {
  const source = readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');
  const { outputText } = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } });
  const imports = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': native, AppThemeProvider: { useAppTheme: () => theme },
    layoutTokens: { spacing, typography: {}, radius: {} }, ...additions,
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
    react: { useState: (value) => [slot++ === 3 ? panel : value, () => {}], useEffect() {}, useMemo: (fn) => fn(), useCallback: (fn) => fn },
    useTransactionActionSheet: { useTransactionActionSheet: () => ({ open() {}, registerRow() {} }) },
    TransactionChanges: { useTransactionChangeListener() {} },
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

test('only Overview shows the merged period and spending card above all three subtabs', () => {
  for (const tab of ['transactions', 'daily', 'breakdown']) {
    const screen = itemDetail('overview', tab);
    const [sections, overview] = screen.props.children[0].props.children;
    assert.equal(sections.type, 'PanelTabs');
    const [summary, , tabs, boundary] = overview.props.children;
    assert.equal(summary.type, 'BudgetItemPeriodSummary');
    assert.equal(summary.props.period, budget);
    assert.equal(summary.props.item, item);
    assert.equal(tabs.type, 'BudgetDetailTabs');
    const body = boundary.props.children.props.children;
    if (tab === 'transactions') {
      const list = body.props.children[1];
      assert.equal(list.type, 'BudgetTransactionList');
      assert.equal(typeof list.props.onOpen, 'function');
      assert.equal(typeof list.props.registerRow, 'function');
    }
    if (tab === 'daily') {
      assert.equal(body.props.fromDate, '2026-10-01');
      assert.equal(body.props.toDate, '2026-10-24');
    }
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
  assert.equal(eyebrow, null);
  assert.equal(row.props.style.flexDirection, 'row');
  const [icon, copy] = row.props.children;
  assert.equal(icon, props.titleLeading);
  assert.equal(copy.props.children.type, 'ScreenHeading');
  assert.equal(copy.props.children.props.title, 'Car Ownership');
  assert.equal(navigation.props.children[0].type, 'BackLink');
});

test('the period card communicates status without confusing a minimum target or a system item with a limit', () => {
  const period = { ...budget };
  const { BudgetItemPeriodSummary } = load('features/budgets/presentation/components/BudgetItemPeriodSummary.tsx', {
    budgetFormatting: { formatLongMonth: () => 'October 2026', formatDayMonth: (value) => dates[value], formatCurrency: (value) => 'R' + value },
    budgetItemOverviewPresentation: { itemBudgetStatus: (spent, target, min) => ({
      state: min ? 'short' : spent > target ? 'over' : 'left', difference: Math.abs(spent - target), percent: spent / target * 100, stop: 50,
    }) },
  });
  const show = (fields) => BudgetItemPeriodSummary({ period, item: { ...item, amount: 100, spentAmount: 200, ...fields } });
  assert.equal(show({}).props.children[0].props.accessibilityLabel, 'Budget period: October 2026 · 1 Oct – 24 Oct');
  const allText = (node) => typeof node === 'string' ? node : Array.isArray(node) ? node.map(allText).join(' ')
    : node?.props ? allText(node.props.children) : '';
  assert.match(allText(show({})), /R100 over budget.*200% used/);
  assert.match(allText(show({ spentAmount: 75 })), /R25 left.*75% used/);
  assert.match(allText(show({ isMinimumAmount: true, spentAmount: 75 })), /Budget target.*R25 below target/);
  assert.doesNotMatch(allText(show({ isSystemGenerated: true })), /Budget limit|% used|over budget/);
});

test('the spend filter uses names only and applies the draft, without changing the Transactions subtab', () => {
  const state = [];
  let slot = 0;
  const react = { useState: (initial) => {
    const index = slot++;
    if (!(index in state)) state[index] = initial;
    return [state[index], (update) => { state[index] = typeof update === 'function' ? update(state[index]) : update; }];
  } };
  const imports = {
    react, 'kmlabs.components.reactnative': { Icon: 'Icon' },
    SessionActivity: { useSessionInteraction: () => () => {} },
    budgetFormatting: { formatCurrency: (amount) => 'R' + amount },
  };
  const { BudgetDailySpendView } = load('features/budgets/presentation/components/BudgetDailySpendView.tsx', imports);
  const find = (node, type) => Array.isArray(node) ? node.flatMap((value) => find(value, type))
    : node?.props ? [ ...(node.type === type ? [node.props] : []), ...find(node.props.children, type) ] : [];
  let active;
  const props = { mode: 'bars', group: 'Example', groups: ['Example', 'Second'], total: 100, count: 2,
    points: [{ date: '2026-10-04', amount: 100, transactionCount: 2 }], onGroupChange: (value) => { active = value; } };
  const render = () => { slot = 0; return BudgetDailySpendView(props); };
  const initial = render();
  assert.equal(initial.type, 'Panel');
  assert.equal(find(initial, 'ChartValuesDisclosure')[0].expanded, false);
  find(initial, 'ChartValuesDisclosure')[0].onToggle();
  assert.equal(find(render(), 'ChartValuesDisclosure')[0].expanded, true);
  assert.ok(find(render(), 'Text').some(({ accessibilityLabel }) => /^0?4 Oct\.?: 2 transactions$/.test(accessibilityLabel ?? '')));
  find(initial, 'Pressable').find((entry) => entry.accessibilityLabel?.startsWith('Filter daily spend')).onPress();
  const picker = find(render(), 'BudgetChoiceSheet')[0];
  assert.equal(picker.confirmLabel, 'Apply');
  assert.deepEqual(picker.options.map(picker.labelFor), ['All groups', 'Example', 'Second']);
  assert.equal(active, undefined);
  picker.onSelect(2);
  assert.equal(active, 'Second');
});

test('breakdown puts Bars and Pie in the same card and uses the same groups, counts and shares', () => {
  const { BudgetItemBreakdownView } = load('features/budgets/presentation/components/BudgetItemBreakdownView.tsx', {
    'react-native': { ...native, useWindowDimensions: () => ({ width: 360 }) },
    budgetBreakdownPresentation: { breakdownPaletteColor: () => 'red' },
    budgetFormatting: { formatCurrency: (value) => 'R' + value },
  });
  const find = (node, type) => Array.isArray(node) ? node.flatMap((value) => find(value, type))
    : node?.props ? [ ...(node.type === type ? [node.props] : []), ...find(node.props.children, type) ] : [];
  const render = (chartType) => BudgetItemBreakdownView({ chartType, total: 100, entries: [
    { name: 'First', amount: 75, transactionCount: 2 }, { name: 'Second', amount: 25, transactionCount: 1 },
  ] });
  const bars = render('bar');
  const pie = render('pie');
  assert.equal(bars.type, 'Panel');
  assert.deepEqual(find(bars, 'ChartTrack').map(({ percent }) => percent), [75, 25]);
  assert.equal(find(pie, 'BudgetBreakdownRing')[0].total, 100);
  for (const tree of [bars, pie]) {
    const labels = find(tree, 'Text').map(({ children }) => children);
    assert.ok(labels.includes('First') && labels.includes('2 transactions') && labels.includes('1 transaction'));
    assert.ok(labels.some((label) => typeof label === 'string' && /75[,.]0/.test(label)));
  }
});
