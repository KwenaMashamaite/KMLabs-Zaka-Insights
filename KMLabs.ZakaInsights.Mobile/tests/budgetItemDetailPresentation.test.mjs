import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const jsx = (type, props) => ({ type, props });
const native = { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (value) => value, hairlineWidth: 1 } };
const spacing = { xs: 4, sm: 8, md: 12, screen: 20 };
const theme = { colors: { informationText: 'info', muted: 'muted', positive: 'green', error: 'red', text: 'text', feedback: { info: { border: 'gold' } } } };
function load(path, additions) {
  const source = readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');
  const { outputText } = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } });
  const imports = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': native, AppThemeProvider: { useAppTheme: () => theme },
    layoutTokens: { spacing, typography: {}, radius: {} },
    SessionActivity: { useSessionInteraction: () => () => {} }, ...additions,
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
function itemDetail(panel, detailView = 'transactions', {
  editable = false, actions = false, deleting = false, onOpenActions = () => {}, navigation = {},
  activePeriod = budget, activeItem = item,
} = {}) {
  let slot = 0;
  const { BudgetItemDetailView } = load('features/budgets/presentation/BudgetItemDetailView.tsx', {
    '@react-navigation/native': { usePreventRemove() {} },
    react: { useState: (value) => {
      const index = slot++;
      return [index === 3 ? panel : index === 0 ? actions : value, index === 0 ? onOpenActions : () => {}];
    }, useEffect() {}, useMemo: (fn) => fn(), useCallback: (fn) => fn },
    useTransactionActionSheet: { useTransactionActionSheet: () => ({ open() {}, registerRow() {} }) },
    TransactionChanges: { useTransactionChangeListener() {} },
    useRecordBack: { useRecordBack: () => () => {} },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
    budgetStyles: { createBudgetStyles: () => ({}) },
    BudgetItemSetupView: { BudgetItemSetupContent: 'BudgetItemSetupContent' },
    useBudgetItemSetup: { useBudgetItemSetup: () => ({ activity: 'idle', refresh() {} }) },
    BudgetRecurringHistoryView: { BudgetRecurringHistoryContent: 'BudgetRecurringHistoryContent' },
    budgetFormatting: { formatLongMonth: () => 'October 2026', formatDayMonth: (value) => dates[value] },
    useBudgetItemDetailsViewModel: { useBudgetItemDetailsViewModel: () => ({
      data: { item: activeItem, budget: activePeriod }, editable, isDeleting: deleting,
      state: { data: { item: activeItem }, activity: 'idle' }, transactions: { data: [], activity: 'idle' }, detailView,
      series: { count: 0, breakdown: [], total: 0 }, composition: { points: [], count: 0, total: 0 },
    }) },
  });
  return BudgetItemDetailView({ budget: activePeriod, budgetItem: activeItem, navigation, client: {} });
}

test('only Overview shows the merged period and spending card above all three subtabs', () => {
  for (const tab of ['transactions', 'daily', 'breakdown']) {
    const screen = itemDetail('overview', tab);
    const [sections, overview] = screen.props.children[0].props.children;
    assert.equal(sections.type, 'PanelTabs');
    const [summary, tabs, boundary] = overview.props.children;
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
  assert.equal(rulesContent.props.children.type, 'BudgetItemSetupContent');
  const ruleTabs = rules.props.children[0].props.children[0].props.options;
  assert.ok(ruleTabs.some(({ value, label }) => value === 'rules' && label === 'Setup'));
  assert.equal(rules.props.header.props.description, 'Review this item’s settings and matching rules.');
  assert.equal(rules.props.header.props.action, undefined);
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
  const chartGroup = find(initial, 'View').find(({ style, children }) => style?.gap === spacing.xs && Array.isArray(children) && children[0]?.type === 'BudgetChartSwitch');
  assert.ok(chartGroup);
  assert.ok(find(chartGroup.children, 'BudgetDailySpendPlot').length);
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
  for (const tree of [bars, pie]) assert.ok(find(tree, 'View').some(({ style, children }) => style?.gap === spacing.xs && Array.isArray(children) && children[0]?.type === 'BudgetChartSwitch'));
  assert.deepEqual(find(bars, 'ChartTrack').map(({ percent }) => percent), [75, 25]);
  assert.equal(find(pie, 'BudgetBreakdownRing')[0].total, 100);
  for (const tree of [bars, pie]) {
    const labels = find(tree, 'Text').map(({ children }) => children);
    assert.ok(labels.includes('First') && labels.includes('2 transactions') && labels.includes('1 transaction'));
    assert.ok(labels.some((label) => typeof label === 'string' && /75[,.]0/.test(label)));
  }
});

test('Actions moves from the header into the overview card only for editable items, with the existing mutation guard', () => {
  const opened = [];
  const { canChangeBudgetItem } = load('features/budgets/viewmodels/budgetMutationRules.ts', {});
  const activePeriod = { ...budget, id: 8, isFinalized: false };
  const activeItem = { ...item, budgetId: 8, budgetMonth: budget.month };
  const variants = [
    { period: activePeriod, row: activeItem, editable: true },
    { period: { ...activePeriod, isFinalized: true }, row: activeItem, editable: false },
    { period: activePeriod, row: { ...activeItem, isSystemGenerated: true }, editable: false },
    { period: activePeriod, row: { ...activeItem, budgetId: 9 }, editable: false },
  ];
  for (const { period, row, editable } of variants) {
    assert.equal(canChangeBudgetItem(period, row), editable);
    for (const tab of ['transactions', 'daily', 'breakdown']) {
      const screen = itemDetail('overview', tab, { activePeriod: period, activeItem: row, editable, actions: true,
        onOpenActions: (value) => opened.push(value) });
      assert.equal(screen.props.header.props.action, undefined);
      const [summary] = screen.props.children[0].props.children[1].props.children;
      assert.equal(typeof summary.props.onOpenActions === 'function', editable);
      assert.equal(screen.props.children.find((node) => node?.type === 'BudgetItemActionSheet').props.visible, editable);
      summary.props.onOpenActions?.();
    }
  }
  assert.deepEqual(opened, [true, true, true]);
  const busy = itemDetail('overview', 'daily', { editable: true, deleting: true });
  assert.equal(busy.props.children[0].props.children[1].props.children[0].props.actionsDisabled, true);
});

test('the full-width summary button opens the budget item menu, not the transaction menu', () => {
  const open = [];
  const { BudgetItemPeriodSummary } = load('features/budgets/presentation/components/BudgetItemPeriodSummary.tsx', {
    'kmlabs.components.reactnative': { ActionButton: 'ActionButton', Icon: 'Icon' },
    budgetFormatting: { formatLongMonth: () => 'October 2026', formatDayMonth: (value) => dates[value], formatCurrency: (value) => 'R' + value },
    budgetItemOverviewPresentation: { itemBudgetStatus: () => ({ state: 'over', difference: 100, percent: 200, stop: 50 }) },
  });
  const props = { period: budget, item: { ...item, spentAmount: 200, amount: 100 } };
  assert.equal(BudgetItemPeriodSummary(props).props.children.at(-1), null);
  const button = BudgetItemPeriodSummary({ ...props, onOpenActions: () => open.push(true) }).props.children.at(-1);
  assert.equal(button.type, 'ActionButton');
  assert.equal(button.props.label, 'Actions');
  assert.equal(button.props.style[0].alignSelf, 'stretch');
  assert.equal(button.props.leading().props.children.props.name, 'more');
  button.props.onPress();
  assert.deepEqual(open, [true]);
});

test('the sheet has the item name and distinct Edit and Remove rows, and Remove still opens confirmation', async () => {
  const { BudgetItemActionSheet } = load('features/budgets/presentation/components/BudgetItemActionSheet.tsx', {});
  const events = [];
  const sheet = BudgetItemActionSheet({ title: item.name, visible: true,
    onCancel: () => events.push('close'), onEdit: () => events.push('edit'), onDelete: () => events.push('request removal') });
  assert.equal(sheet.type, 'BottomSheet');
  assert.equal(sheet.props.title, 'Budget item actions');
  assert.equal(sheet.props.subtitle, item.name);
  assert.equal(sheet.props.footer, undefined);
  const rows = sheet.props.children.props.children.map((row) => row.type(row.props));
  assert.deepEqual(rows.map(({ props }) => props.accessibilityLabel), ['Edit budget item', 'Remove budget item']);
  assert.deepEqual(rows.map(({ props }) => props.children[0].props.children.props.name), ['edit', 'trash']);
  assert.equal(rows[1].props.children[1].props.children[0].props.style[1].color, theme.colors.error);
  rows[0].props.onPress();
  rows[1].props.onPress();
  sheet.props.onClose();
  assert.deepEqual(events, ['edit', 'request removal', 'close']);
  const raw = readFileSync(new URL('../src/features/budgets/presentation/BudgetItemDetailView.tsx', import.meta.url), 'utf8');
  assert.match(raw, /onDelete=\{\(\) => \{[^}]*setDeleteVisible\(true\)/);
  assert.match(raw, /onConfirm=\{async \(\) => \{ if \(await model.deleteItem\(item.id\)\)/);
});

test('Setup shows minimum target, frequency and finalised status without spending or Actions', () => {
  const { BudgetItemPeriodSummary } = load('features/budgets/presentation/components/BudgetItemPeriodSummary.tsx', {
    'kmlabs.components.reactnative': { ActionButton: 'ActionButton', Icon: 'Icon' },
    budgetFormatting: { formatLongMonth: () => 'October 2026', formatDayMonth: (value) => dates[value], formatCurrency: (value) => 'R' + value },
    budgetItemOverviewPresentation: { itemBudgetStatus: () => ({ state: 'short', difference: 90, percent: 10, stop: 100 }) },
  });
  const summary = BudgetItemPeriodSummary({ setup: true, period: budget, onOpenActions: () => assert.fail(),
    item: { ...item, isMinimumAmount: true, amount: 100, spentAmount: 10 } });
  const allText = (node) => typeof node === 'string' ? node : Array.isArray(node) ? node.map(allText).join(' ')
    : node?.props ? allText(node.props.children) : '';
  const copy = allText(summary);
  assert.match(copy, /Finalised.*Minimum target.*R100.*Frequency.*Monthly/);
  assert.doesNotMatch(copy, /Spent|below target|Actions/);
  assert.equal(summary.props.children.at(-1), null);
  const once = BudgetItemPeriodSummary({ setup: true, period: { ...budget, isFinalized: false },
    item: { ...item, isRecurring: false, amount: 120, spentAmount: 10 } });
  assert.match(allText(once), /Budget limit.*R120.*Once/);
  assert.doesNotMatch(allText(once), /Finalised/);
});

test('Setup separates linked sections and direct versus inherited rules, and toggles the rule disclosure', () => {
  let expanded = true;
  const events = [];
  const { BudgetItemSetupContent } = load('features/budgets/presentation/BudgetItemSetupView.tsx', {
    react: { useState: () => [expanded, (value) => { expanded = value; }] },
    'kmlabs.components.reactnative': { Icon: 'Icon' },
    useOpenBudgetRecord: { useOpenBudgetRecord: () => ({ pending: null, open: (id) => events.push(['budget', id]) }) },
    budgetPeriodRules: { canonicalBudgetMonth: (value) => value.slice(0, 7) },
    budgetItemSetupData: { budgetSetupRelationships: (input) => ({
      included: input.components.filter((c) => !c.isExcluded), excluded: input.components.filter((c) => c.isExcluded),
    }) },
  });
  const row = { ...item, transactionCategoryId: 7, transactionCategoryName: 'Dining',
    parentBudgetItemName: 'Household', parentBudgetItemId: 2,
    components: [{ budgetItemId: 3, name: 'Included', isExcluded: false }, { budgetItemId: 4, name: 'Excluded', isExcluded: true }],
    rules: [{ id: 1, name: 'Direct' }] };
  const props = { budget, item: row, navigation: { push: (...args) => events.push(args) },
    setup: { activity: 'idle', data: { group: { id: 7, name: 'Dining', icon: 'dining' },
      inheritedRules: [{ id: 2, name: 'Inherited' }], itemIcons: new Map([[2, 'home']]) } } };
  const find = (node, predicate) => Array.isArray(node) ? node.flatMap((entry) => find(entry, predicate))
    : node?.props ? [...(predicate(node) ? [node] : []), ...find(node.props.children, predicate)] : [];
  const byName = (tree, name) => find(tree, (node) => node.type?.name === name);
  const tree = BudgetItemSetupContent(props);
  assert.deepEqual(byName(tree, 'SetupSection').map(({ props }) => [props.title, props.count]), [
    ['Category group', undefined], ['Parent budget item', undefined], ['Included budget items', 1], ['Excluded budget items', 1],
  ]);
  const links = byName(tree, 'SetupLink');
  links[0].props.onPress();
  links[1].props.onPress();
  assert.deepEqual(events, [['BudgetCategorySetup', { categoryId: 7 }], ['budget', 2]]);
  assert.equal(links[1].props.artwork.props.icon, 'home');
  assert.deepEqual(byName(tree, 'RuleSection').map(({ props }) => [props.title, props.rules[0].name]),
    [['On this budget item', 'Direct'], ['From the Dining group', 'Inherited']]);
  const trigger = find(tree, (node) => node.props.accessibilityLabel === 'Matching rules, 2')[0];
  assert.equal(trigger.props.accessibilityState.expanded, true);
  trigger.props.onPress();
  assert.deepEqual(byName(BudgetItemSetupContent(props), 'RuleSection'), []);
});

test('Setup empty state points to Overview only when edit is available', () => {
  const { BudgetItemSetupContent } = load('features/budgets/presentation/BudgetItemSetupView.tsx', {
    react: { useState: (initial) => [initial, () => {}] },
    'kmlabs.components.reactnative': { Icon: 'Icon' },
    useOpenBudgetRecord: { useOpenBudgetRecord: () => ({ pending: null }) },
    budgetItemSetupData: { budgetSetupRelationships: () => ({ included: [], excluded: [] }) },
  });
  const props = { budget, item: { ...item, rules: [] }, setup: { activity: 'idle' }, navigation: {} };
  assert.match(BudgetItemSetupContent({ ...props, editable: true }).props.children.at(-1).props.message, /Overview.*Actions/);
  assert.doesNotMatch(BudgetItemSetupContent({ ...props, editable: false }).props.children.at(-1).props.message, /Actions/);
});

test('Setup loads only the linked category and relationship icons and formats rule copy without repeating the category', async () => {
  const { loadBudgetItemSetup, budgetSetupRuleCopy } = load('features/budgets/viewmodels/budgetItemSetupData.ts', {
    bankProviderPresentation: { bankProviderPresentation: () => ({ label: 'Capitec Bank' }) },
    DescriptionMatchType: { descriptionMatchTypes: [{ value: 2, label: 'Contains' }] },
  });
  const calls = [];
  const client = { getCategories: async () => [{ id: 7, name: 'Dining' }],
    getGroupingCategoryRules: async (id) => { calls.push(['rules', id]); return [{ id: 19, isExcluded: true }]; } };
  const budgets = { getBudgetItems: async (id, month) => { calls.push(['items', id, month]); return [{ id: 4, icon: 'food' }]; } };
  const signal = new AbortController().signal;
  const none = await loadBudgetItemSetup(budgets, client, 2, '2026-10', undefined, false, signal);
  assert.deepEqual(calls, []);
  assert.deepEqual(none.inheritedRules, []);
  const linked = await loadBudgetItemSetup(budgets, client, 2, '2026-10', 7, true, signal);
  assert.deepEqual(calls, [['rules', 7], ['items', 2, '2026-10']]);
  assert.deepEqual(linked.inheritedRules, [{ id: 19, isExcluded: true }]);
  assert.equal(linked.itemIcons.get(4), 'food');
  assert.deepEqual(budgetSetupRuleCopy({ provider: 'Capitec', category: 'Groceries' }),
    { title: 'Groceries', subtitle: 'Capitec Bank', description: undefined });
  assert.deepEqual(budgetSetupRuleCopy({ name: 'Parking', provider: 'Capitec', category: 'Car', descriptionMatchType: 2, descriptionValue: 'Monthly' }),
    { title: 'Parking', subtitle: 'Capitec Bank · Car', description: 'Description contains “Monthly”' });
});

test('only system items attach the managed message to the Overview tab info panel', () => {
  const managed = itemDetail('overview', 'transactions', { activeItem: { ...item, isSystemGenerated: true } });
  const [tabs, overview] = managed.props.children[0].props.children;
  assert.equal(tabs.props.value, 'overview');
  assert.deepEqual(tabs.props.options.find(option => option.value === 'overview').panel, {
    tone: 'info',
    message: 'ZakaInsights manages this budget item for you, so you can’t edit or remove it.',
  });
  assert.equal(tabs.props.options.some(option => option.value === 'rules'), false);
  assert.equal(tabs.props.options.some(option => option.value !== 'overview' && option.panel), false);
  assert.doesNotMatch(JSON.stringify(overview), /ZakaInsights manages this budget item|StateText/);
  const standard = itemDetail('overview').props.children[0].props.children[0];
  assert.equal(standard.props.options.some(option => option.panel), false);
  assert.equal(standard.props.options.some(option => option.value === 'rules'), true);
});
