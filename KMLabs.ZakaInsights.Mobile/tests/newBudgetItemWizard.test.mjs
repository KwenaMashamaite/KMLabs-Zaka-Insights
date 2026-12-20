import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const element = (type, props, key) => ({ type, props, key });
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node?.props ? [] : [
    ...(node.type === type ? [node.props] : []),
    ...find(node.props.children, type), ...find(node.props.footer, type), ...find(node.props.pinned, type),
  ];
const action = (tree, label) => find(tree, 'ActionButton').find((button) => button.label === label);
const load = (path, modules) => {
  const src = readFileSync(new URL(path, import.meta.url), 'utf8');
  const js = ts.transpileModule(src, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const exports = {};
  new Function('require', 'exports', js)((name) => {
    const key = name.split('/').at(-1);
    return modules[name] ?? modules[key] ?? { [key]: key };
  }, exports);
  return exports;
};
function harness(extra = {}) {
  let index = 0;
  const slots = [];
  return {
    reset: () => { index = 0; },
    modules: {
      'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
      'react-native': { Text: 'Text', View: 'View', Pressable: 'Pressable', Keyboard: { dismiss() {} }, StyleSheet: { create: (v) => v } },
      react: {
        useState: (initial) => {
          const slot = index++;
          if (!(slot in slots)) slots[slot] = initial;
          return [slots[slot], (value) => { slots[slot] = typeof value === 'function' ? value(slots[slot]) : value; }];
        },
        useCallback: (callback) => callback,
        useEffect() {},
      },
      AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
      layoutTokens: { spacing: {}, radius: {}, typography: {} },
      ...extra,
    },
  };
}

test('budget calendar shows its actual period and will not accept an out-of-period day', () => {
  const h = harness({ 'kmlabs.components.reactnative': { DatePicker: 'DatePicker' } });
  const { CalendarDatePicker } = load('../src/shared/components/CalendarDatePicker.tsx', h.modules);
  let applied;
  let closed = false;
  const render = () => {
    h.reset();
    return CalendarDatePicker({ title: 'End date', subtitle: 'Choose a date within your budget period.',
      value: '2026-11-24', start: '2026-10-25T00:00:00Z', end: '2026-11-24T23:59:59Z', actionLabel: 'Apply',
      onSelect: (date) => { applied = date; }, onClose: () => { closed = true; } });
  };
  const sheet = render();
  assert.equal(sheet.props.title, 'End date');
  assert.equal(sheet.props.subtitle, 'Choose a date within your budget period.');
  const [picker] = find(sheet, 'DatePicker');
  assert.equal(picker.min, '2026-10-25');
  assert.equal(picker.max, '2026-11-24');
  picker.choose('2026-11-25');
  assert.equal(find(render(), 'DatePicker')[0].selectedValue, '2026-11-24');
  picker.choose('2026-10-25');
  action(render(), 'Apply').onPress();
  assert.equal(applied, '2026-10-25');
  assert.equal(closed, true);
});

test('new item moves from Details to Matching, applies a category and preserves details on back', async () => {
  const model = {
    name: '', amountEntryMode: 'amount', amount: '', resolvedAmount: 0,
    fromDate: '2026-10-25', toDate: '2026-11-24', icon: 'dining',
    categories: [{ id: 7, name: 'Dining Out', icon: 'dining' }], categoryId: null, categoriesState: { data: [] },
    componentBudgetIds: [], excludedComponentBudgetItemIds: [], availableComponents: [], rules: [],
    get isSaveDisabled() { return this.categoryId === null; },
    setCategoryId: (value) => { model.categoryId = value; },
    setName: (value) => { model.name = value; },
    setAmount: (value) => { model.amount = value; model.resolvedAmount = Number(value); },
    save: async () => { model.saved = { name: model.name, categoryId: model.categoryId }; return { id: 1, name: model.name }; },
  };
  const h = harness({
    native: { usePreventRemove() {} },
    budgetPeriodRules: { canonicalBudgetMonth: () => '2026-11' },
    useLoadBoundary: { useLoadBoundary: () => ({}) },
    useLoadRefreshControl: { useLoadRefreshControl: () => null },
    useBudgetItemFormViewModel: { useBudgetItemFormViewModel: () => model },
    budgetFormatting: { formatCurrency: (v) => 'R' + v, formatLongMonth: () => 'November 2026' },
    budgetIconCatalog: { resolveBudgetIcon: () => ({ label: 'Dining' }) },
  });
  const { NewBudgetItemWizard } = load('../src/features/budgets/presentation/NewBudgetItemWizard.tsx', h.modules);
  const render = () => {
    h.reset();
    return NewBudgetItemWizard({ budget: { id: 1, month: '2026-11-01', periodStartDate: model.fromDate, periodEndDate: model.toDate }, client: {}, navigation: {}, items: [] });
  };
  assert.equal(action(render(), 'Continue').disabled, true);
  find(render(), 'TextField').find(({ label }) => label === 'Budget item name').onChangeText('Food & dining');
  find(render(), 'TextField').find(({ label }) => label === 'Budget amount').onChangeText('5000');
  find(render(), 'BudgetSetupField').find(({ label }) => label === 'To').onPress();
  assert.match(render().props.subtitle, /25 Oct.+24 Nov 2026/);
  render().props.onClose();
  action(render(), 'Continue').onPress();
  assert.equal(action(render(), 'Create budget item').disabled, true);
  find(render(), 'BudgetSetupField').find(({ label }) => label.startsWith('Category group')).onPress();
  find(render(), 'BudgetSetupChoice').find(({ label }) => label === 'Dining Out').onPress();
  assert.equal(model.categoryId, null);
  action(render(), 'Apply').onPress();
  assert.equal(model.categoryId, 7);
  find(render(), 'Pressable').find(({ accessibilityLabel }) => accessibilityLabel === 'Back to details').onPress();
  assert.equal(find(render(), 'TextField').find(({ label }) => label === 'Budget item name').value, 'Food & dining');
  action(render(), 'Continue').onPress();
  await action(render(), 'Create budget item').onPress();
  assert.deepEqual(model.saved, { name: 'Food & dining', categoryId: 7 });
});
