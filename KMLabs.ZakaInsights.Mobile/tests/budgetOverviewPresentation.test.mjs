import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { budgetAmounts, filterBudgetItems, isOtherIncome, isUnallocated } from '../src/features/budgets/viewmodels/budgetWorkspaceData.ts';
import { canFinalizeBudget } from '../src/features/budgets/viewmodels/budgetMutationRules.ts';
import { isBudgetPeriodReadOnly } from '../src/features/budgets/viewmodels/budgetPeriodRules.ts';
import { budgetItemCardPresentation } from '../src/features/budgets/viewmodels/budgetItemCardPresentation.ts';

const jsx = (type, props) => ({ type, props });
const spacing = { sm: 8, md: 12 };
const budget = { id: 1, month: '2026-10-01', periodStartDate: '2026-09-25', periodEndDate: '2026-10-24',
  amount: 250, availableAmount: 0, payDay: 25, budgetItemCount: 0 };
const colors = { muted: 'muted', softBorder: 'border', feedback: { error: { foreground: 'red', border: 'red', surface: 'tinted-red' }, success: { foreground: 'green' }, warning: { foreground: 'amber' }, info: { foreground: 'accent', surface: 'tinted', border: 'accent-border' } } };

function loadView(name, overrides = {}) {
  const source = readFileSync(new URL(`../src/features/budgets/presentation/${name}.tsx`, import.meta.url), 'utf8');
  const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const exports = {};
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    react: { useState: (initial) => [initial, () => {}], useEffect() {}, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (value) => value },
      useWindowDimensions: () => ({ width: 360, fontScale: 1 }) },
    '@react-navigation/native': { usePreventRemove: () => {} },
    'kmlabs.components.reactnative': { Pill: 'Pill', DashedEmptyState: 'DashedEmptyState' },
    AppThemeProvider: { useAppTheme: () => ({ colors }) },
    SessionActivity: { useSessionInteraction: () => () => {} },
    layoutTokens: { spacing, typography: {}, radius: {} },
    budgetPeriodRules: { isBudgetPeriodReadOnly },
    budgetWorkspaceData: { budgetAmounts, filterBudgetItems },
    budgetMutationRules: { canFinalizeBudget: (value) => canFinalizeBudget(value, new Date(2026, 9, 25)) },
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

function render({ state, selectedBudget = null, workspaceView = 'budgets', search = '', navigation = {}, react, onFinalize, onDelete, clearActionError = () => {}, savedPeriod }) {
  const view = loadView('BudgetsOverviewView', {
    ...(react ? { react: { useEffect() {}, ...react } } : {}),
    useBudgetsOverviewViewModel: { useBudgetsOverviewViewModel: () => ({ state, selectedBudget, workspaceView, search, clearActionError, finalize: onFinalize, deletePeriod: onDelete }),
      getBudgetKey: ({ id }) => String(id) },
  });
  return view({ client: {}, navigation, savedPeriod });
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

test('Finalize budget sits inside the allocation card and still requires confirmation', async () => {
  const selectedBudget = { ...budget, isCommitted: true, isFinalized: false };
  const state = { data: { budgets: [selectedBudget], items: [] }, activity: 'idle' };
  const slots = [];
  let index = 0;
  const react = { useState: (initial) => {
    const slot = index++;
    if (!(slot in slots)) slots[slot] = initial;
    return [slots[slot], (value) => { slots[slot] = value; }];
  } };
  const requests = [];
  const onFinalize = async (key) => { requests.push(key); return true; };
  const view = () => { index = 0; return render({ state, selectedBudget, react, onFinalize }); };
  const card = loadView('components/BudgetAllocationCard')(find(view(), 'BudgetAllocationCard')[0]);
  const [button] = find(card, 'Pressable');
  assert.equal(button.accessibilityLabel, 'Finalize budget');
  assert.equal(button.style({ pressed: false })[1].backgroundColor, 'tinted');
  assert.equal(find(card, 'ControlIcon')[0].name, 'check-circle');
  assert.equal(find(view(), 'BudgetConfirmationSheet')[0].visible, false);
  button.onPress();
  assert.deepEqual(requests, []);
  const [confirmation] = find(view(), 'BudgetConfirmationSheet');
  assert.equal(confirmation.visible, true);
  await confirmation.onConfirm();
  assert.deepEqual(requests, ['1']);
  assert.equal(find(view(), 'BudgetConfirmationSheet')[0].visible, false);

  const noFinalize = render({ state, selectedBudget: { ...selectedBudget, isFinalized: true } });
  assert.equal(find(noFinalize, 'BudgetAllocationCard')[0].onFinalize, undefined);
  const refreshing = render({ state: { ...state, activity: 'refresh' }, selectedBudget });
  const blocked = loadView('components/BudgetAllocationCard')(find(refreshing, 'BudgetAllocationCard')[0]);
  assert.equal(find(blocked, 'Pressable')[0].disabled, true);
});

test('one Add item button stays next to the heading above search and empty state has no notice or action', () => {
  const selectedBudget = { ...budget, isFinalized: false };
  const state = { data: { budgets: [selectedBudget], items: [] }, activity: 'idle' };
  const calls = [];
  const tree = render({ state, selectedBudget, navigation: { navigate: (...args) => calls.push(args) } });
  const heading = find(tree, 'View').find(({ children }) =>
    Array.isArray(children) && children.some((child) => child?.type === 'Text' && child.props.children === 'Budget items'));
  const [button] = find(heading.children, 'ActionButton');
  assert.equal(button.label, 'Add item');
  assert.equal(button.icon, 'plus');
  assert.equal(find(tree, 'ActionButton').filter(({ label }) => label === 'Add item').length, 1);
  assert.equal(find(tree, 'SearchField').length, 1);
  assert.equal(find(tree, 'DashedEmptyState')[0].title, 'No budget items yet');
  assert.equal(find(tree, 'FeedbackNotice').length, 0);
  button.onPress();
  assert.deepEqual(calls, [['BudgetItemForm', { budget: selectedBudget, items: [] }]]);
  const finalized = render({ state, selectedBudget: { ...selectedBudget, isFinalized: true } });
  assert.equal(find(finalized, 'ActionButton').length, 0);
  assert.equal(find(finalized, 'DashedEmptyState')[0].message, 'No items were added to this period.');
  const filtered = render({ state: { ...state, data: { ...state.data, items: [{ id: 1, name: 'Groceries' }] } },
    selectedBudget, search: 'Fuel' });
  assert.equal(find(filtered, 'DashedEmptyState').length, 0);
  assert.equal(find(filtered, 'FeedbackNotice').length, 0);
  assert.equal(find(filtered, 'EmptyState')[0].actionLabel, 'Clear search');
});

test('Delete budget follows Finalize and is hidden for finalized budgets', () => {
  const state = { activity: 'idle', data: { budgets: [budget], items: [] } };
  const unfinalized = render({ state, selectedBudget: budget });
  const [allocation] = find(unfinalized, 'BudgetAllocationCard');
  const makeCard = loadView('components/BudgetAllocationCard', {
    AppThemeProvider: { useAppTheme: () => ({ colors: { ...colors, feedback: {
      ...colors.feedback, error: { foreground: 'red', border: 'red', surface: 'tinted-red' },
    } } }) },
  });
  const labels = (tree) => find(tree, 'Pressable').map(button => button.accessibilityLabel);
  assert.deepEqual(labels(makeCard({ ...allocation, onFinalize() {} })), ['Finalize budget', 'Delete budget']);
  assert.deepEqual(labels(makeCard({ ...allocation, onFinalize: undefined })), ['Delete budget']);
  assert.equal(find(render({ state, selectedBudget: { ...budget, isFinalized: true } }), 'BudgetAllocationCard')[0].onDelete, undefined);
});

test('only confirming Delete budget triggers deletion of the selected period', async () => {
  let index = 0;
  const slots = [];
  const react = { useState: (initial) => {
    const slot = index++;
    if (!(slot in slots)) slots[slot] = initial;
    return [slots[slot], (value) => { slots[slot] = value; }];
  } };
  const writes = [];
  const state = { activity: 'idle', data: { budgets: [budget], items: [] } };
  const view = () => {
    index = 0;
    return render({ react, state, selectedBudget: budget, onDelete: async key => { writes.push(key); return true; } });
  };
  const getDialog = () => find(view(), 'BudgetConfirmationSheet').find(sheet => sheet.title === 'Delete budget');
  find(view(), 'BudgetAllocationCard')[0].onDelete();
  assert.equal(getDialog().visible, true);
  getDialog().onCancel();
  assert.equal(getDialog(), undefined);
  assert.deepEqual(writes, []);
  find(view(), 'BudgetAllocationCard')[0].onDelete();
  await getDialog().onConfirm();
  assert.deepEqual(writes, ['1']);
  assert.equal(getDialog(), undefined);
});

test('budget success lives in a short bottom overlay and is consumed rather than replayed', (context) => {
  context.mock.timers.enable({ apis: ['setTimeout'] });
  let slots = [];
  let hook = 0;
  let effects = [];
  let effect = 0;
  const react = {
    useState(initial) {
      const i = hook++;
      if (!(i in slots)) slots[i] = initial;
      return [slots[i], (value) => { slots[i] = value; }];
    },
    useEffect(fn, deps) {
      const i = effect++;
      const prior = effects[i];
      if (prior && deps.every((dep, j) => Object.is(dep, prior.deps[j]))) return;
      effects[i] = { deps, cleanup: prior?.cleanup, fn };
    },
  };
  let savedPeriod = { savedItemId: 7, savedItemName: 'Groceries', itemBudgetKey: '1' };
  const navigation = { setParams: (values) => { savedPeriod = { ...savedPeriod, ...values }; } };
  const draw = () => {
    hook = effect = 0;
    const tree = render({ state: { activity: 'idle', data: { budgets: [budget], items: [] } }, selectedBudget: budget, savedPeriod, navigation, react });
    for (const entry of effects) {
      if (!entry.fn) continue;
      entry.cleanup?.();
      entry.cleanup = entry.fn();
      entry.fn = undefined;
    }
    return tree;
  };
  draw();
  const visible = draw();
  assert.equal(visible.props.overlay.type, 'BudgetSuccessToast');
  assert.deepEqual(visible.props.overlay.props.message, { title: 'Budget item saved', detail: 'Groceries' });
  assert.equal(find(visible, 'FeedbackNotice').some(({ tone }) => tone === 'success'), false);
  assert.equal(savedPeriod.savedItemName, undefined);
  assert.equal(savedPeriod.itemBudgetKey, '1');
  context.mock.timers.tick(1999);
  assert.equal(draw().props.overlay.props.message.title, 'Budget item saved');
  context.mock.timers.tick(1);
  assert.equal(draw().props.overlay, null);
  slots = [];
  effects = [];
  assert.equal(draw().props.overlay, null);

  for (const [params, expected] of [
    [{ savedBudgetKey: '1', savedBudgetMonth: '2026-10-01' }, 'Budget period created'],
    [{ savedBudgetKey: '1', savedBudgetMonth: '2026-10-01', editedBudget: true }, 'Budget period updated'],
    [{ removedItemName: 'Groceries', itemBudgetKey: '1' }, 'Budget item removed'],
  ]) {
    savedPeriod = params;
    draw();
    assert.equal(draw().props.overlay.props.message.title, expected);
  }
});
