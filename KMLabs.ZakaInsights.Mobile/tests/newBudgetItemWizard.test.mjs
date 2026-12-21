import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import * as formRules from '../src/features/budgets/viewmodels/budgetItemFormRules.ts';
import * as settingsHelpFormats from '../src/features/settings/presentation/SettingsHelpFormats.ts';
const { groupMatchingRules } = formRules;

const element = (type, props, key) => ({ type, props, key });
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node?.props ? [] : [
    ...((node.type === type || node.type?.name === type) ? [node.props] : []),
    ...(type === 'InformationHelp' && node.type?.name === 'WizardToggle' ? find(node.type(node.props), type) : []),
    ...find(node.props.children, type), ...find(node.props.footer, type), ...find(node.props.pinned, type),
  ];
const action = (tree, label) => find(tree, 'ActionButton').find((button) => button.label === label);
const load = (path, modules) => {
  const src = readFileSync(new URL(path, import.meta.url), 'utf8');
  const js = ts.transpileModule(src, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const exports = {};
  new Function('require', 'exports', js)((name) => {
    const key = name.split('/').at(-1);
    return modules[name] ?? modules[key] ?? (key === 'SettingsHelpFormats' ? settingsHelpFormats : { [key]: key });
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
        useRef: (initial) => ({ current: initial }),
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
    'kmlabs.components.reactnative': { InformationHelp: 'InformationHelp' },
    budgetItemFormRules: { groupMatchingRules },
    DescriptionMatchType: { descriptionMatchTypes: [{ value: 2, label: 'Contains' }] },
    bankProviderPresentation: { bankProviderPresentation: (name) => ({ label: name }) },
    native: { usePreventRemove() {} },
    budgetPeriodRules: { canonicalBudgetMonth: () => '2026-11' },
    useLoadBoundary: { useLoadBoundary: () => ({}) },
    useLoadRefreshControl: { useLoadRefreshControl: () => null },
    useBudgetItemFormViewModel: { useBudgetItemFormViewModel: () => model },
    budgetFormatting: { formatCurrency: (v) => 'R' + v, formatLongMonth: () => 'November 2026' },
    budgetIconCatalog: { resolveBudgetIcon: () => ({ label: 'Dining' }) },
  });
  const { BudgetItemFormView } = load('../src/features/budgets/presentation/BudgetItemFormView.tsx', h.modules);
  const render = () => {
    h.reset();
    return BudgetItemFormView({ budget: { id: 1, month: '2026-11-01', periodStartDate: model.fromDate, periodEndDate: model.toDate }, client: {}, navigation: {}, items: [] });
  };
  const help = find(render(), 'InformationHelp');
  assert.deepEqual(help.map(({ subject }) => subject), ['Minimum target', 'Recurring item']);
  help.forEach(({ document }) => {
    assert.deepEqual(document.blocks.map(({ title }) => title), ['When this setting is on', 'When this setting is off']);
  });
  assert.match(help[0].document.blocks[1].paragraphs[0], /spending limit/);
  assert.match(help[1].document.blocks[0].paragraphs[0], /does not carry over if a month is skipped/);
  assert.match(help[1].document.blocks[1].paragraphs[0], /budget period only/);
  assert.equal(action(render(), 'Continue').disabled, true);
  find(render(), 'TextField').find(({ label }) => label === 'Budget item name').onChangeText('Food & dining');
  find(render(), 'TextField').find(({ label }) => label === 'Budget amount').onChangeText('5000');
  find(render(), 'BudgetSetupField').find(({ label }) => label === 'To').onPress();
  assert.match(render().props.subtitle, /25 Oct.+24 Nov 2026/);
  render().props.onClose();
  action(render(), 'Continue').onPress();
  assert.equal(action(render(), 'Create budget item').disabled, true);
  assert.equal(find(render(), 'EmptyState').some(({ title }) => title === 'No other budget items yet'), true);
  assert.equal(find(render(), 'SheetAction').some(({ label }) => label === 'Include budget items'), false);
  model.rules = [
    { provider: 'Capitec', descriptionValue: 'COFFEE', descriptionMatchType: 2, name: 'Coffee purchases' },
    { provider: 'Discovery', descriptionValue: 'COFFEE', descriptionMatchType: 2, name: 'Coffee purchases' },
  ];
  assert.equal(find(render(), 'Pressable').filter(({ accessibilityLabel }) => accessibilityLabel === 'Edit rule: Coffee purchases').length, 1);
  find(render(), 'Pressable').find(({ accessibilityLabel }) => accessibilityLabel === 'Matching rules').onPress();
  assert.equal(find(render(), 'Pressable').some(({ accessibilityLabel }) => accessibilityLabel === 'Edit rule: Coffee purchases'), false);
  model.rules = [];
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

test('editing a two-bank custom rule replaces both provider entries and saves the real request', async () => {
  const h = harness({
    budgetItemFormRules: formRules,
    budgetFormatting: { monthInputDate: (value) => value },
    budgetIconCatalog: { defaultBudgetIconKey: 'budget' },
    useLoadBoundary: { useLoadBoundary: (key) => ({ data: key.includes('options') ? [
      { provider: 'Capitec', categories: ['Coffee'], descriptions: ['COFFEE SHOP'], descriptionsByCategory: [{ category: 'Coffee', descriptions: ['COFFEE SHOP'] }] },
      { provider: 'Discovery', categories: ['Coffee'], descriptions: ['CAFE', 'coffee shop'], descriptionsByCategory: [{ category: 'Coffee', descriptions: ['CAFE', 'coffee shop'] }] },
    ] : [] }) },
  });
  const { useBudgetItemFormViewModel } = load('../src/features/budgets/viewmodels/useBudgetItemFormViewModel.ts', h.modules);
  let sent;
  const client = { createBudgetItem: async (request) => { sent = request; return { id: 1 }; } };
  const period = { id: 1, month: '2026-11-01', availableAmount: 33000, periodStartDate: '2026-10-25', periodEndDate: '2026-11-24' };
  const render = () => { h.reset(); return useBudgetItemFormViewModel(client, period, [], undefined, 'rule'); };
  let model = render();
  model.setName('Food & dining');
  model.setAmount('5000');
  model.setRuleName('Coffee purchases');
  model.setRuleProviders(['Capitec', 'Discovery']);
  model.setRuleCategory('Coffee');
  model.setDescriptionMatchType(1);
  assert.deepEqual(render().filteredDescriptions, ['COFFEE SHOP']);
  model.setRuleDescription('CAFE');
  assert.equal(render().addRule(), false);
  model.setRuleDescription('COFFEE SHOP');
  assert.equal(render().addRule(), true);
  model = render();
  assert.equal(model.rules.length, 2);
  model.editRule(0, [0, 1]);
  model = render();
  assert.deepEqual(model.ruleProviders, ['Capitec', 'Discovery']);
  model.setDescriptionMatchType(2);
  model.setRuleDescription('COFFEE');
  assert.equal(render().addRule(), true);
  await render().save();
  assert.deepEqual(sent.rules.map(({ provider, category, descriptionMatchType, descriptionValue }) =>
    [provider, category, descriptionMatchType, descriptionValue]), [
    ['Capitec', 'Coffee', 2, 'COFFEE'], ['Discovery', 'Coffee', 2, 'COFFEE'],
  ]);
});

test('bank categories are shared by every selected provider, but custom categories are global', () => {
  const h = harness({
    budgetItemFormRules: formRules,
    budgetFormatting: { monthInputDate: (value) => value },
    budgetIconCatalog: { defaultBudgetIconKey: 'budget' },
    useLoadBoundary: { useLoadBoundary: (key) => ({ data: key.includes('options') ? [
      { provider: 'Capitec', categories: ['Groceries', 'Capitec only'], descriptions: [], descriptionsByCategory: [] },
      { provider: 'Discovery', categories: [' groceries ', 'Discovery only'], descriptions: [], descriptionsByCategory: [] },
      { provider: 'Empty bank', categories: [], descriptions: [], descriptionsByCategory: [] },
    ] : key.includes('custom') ? [{ name: 'Dog care' }] : [] }) },
  });
  const { useBudgetItemFormViewModel } = load('../src/features/budgets/viewmodels/useBudgetItemFormViewModel.ts', h.modules);
  const period = { id: 1, month: '2026-11-01', availableAmount: 33000, periodStartDate: '2026-10-25', periodEndDate: '2026-11-24' };
  const render = () => { h.reset(); return useBudgetItemFormViewModel({}, period, [], undefined, 'rule'); };

  render().setRuleProviders(['Capitec']);
  assert.deepEqual([...render().filteredCategories].sort(), ['Capitec only', 'Groceries']);
  render().setRuleCategory('Capitec only');
  render().setRuleProviders(['Capitec', 'Discovery']);
  assert.deepEqual(render().filteredCategories, ['Groceries']);
  assert.equal(render().ruleCategory, '');
  render().setRuleCategory('Dog care');
  render().setRuleProviders(['Capitec', 'Discovery', 'Empty bank']);
  assert.deepEqual(render().filteredCategories, []);
  assert.equal(render().ruleCategory, 'Dog care');
  assert.equal(render().canAddRule, true);
  assert.equal(render().addRule(), true);
  assert.deepEqual(render().rules.map(({ category }) => category), ['Dog care', 'Dog care', 'Dog care']);
  render().setRuleProviders(['Capitec', 'Discovery']);
  render().setRuleCategory('Discovery only');
  assert.equal(render().canAddRule, false);
});

test('exact descriptions intersect after applying the category scope', () => {
  const options = [
    { provider: 'A', descriptions: ['Shared', 'A only', 'Wrong scope'], descriptionsByCategory: [
      { category: 'Groceries', descriptions: ['Shared', 'A only', 'Wrong scope'] },
    ] },
    { provider: 'B', descriptions: ['shared', 'B only', 'Wrong scope'], descriptionsByCategory: [
      { category: 'Groceries', descriptions: ['shared', 'B only'] },
      { category: 'Other', descriptions: ['Wrong scope'] },
    ] },
  ];
  assert.deepEqual(formRules.sharedRuleDescriptions(['A'], options, 'Groceries'), ['A only', 'Shared', 'Wrong scope']);
  assert.deepEqual(formRules.sharedRuleDescriptions(['A', 'B'], options, 'Groceries'), ['Shared']);
  assert.deepEqual(formRules.sharedRuleDescriptions(['A', 'B'], options, ''), ['Shared', 'Wrong scope']);
  assert.deepEqual(formRules.sharedRuleDescriptions(['A', 'B', 'C'], options, 'Groceries'), []);
});

test('Edit uses the same steps, prefills existing data and updates the original item', async () => {
  const budget = { id: 3, month: '2026-11-01', availableAmount: 30000, periodStartDate: '2026-10-25', periodEndDate: '2026-11-24' };
  const dates = { fromDate: '2026-10-28', toDate: '2026-11-20' };
  const rule = { provider: 'Capitec', category: 'Groceries', descriptionMatchType: null, descriptionValue: null, name: 'Groceries rule' };
  const budgetItem = {
    id: 42, name: 'Groceries', amount: 800, ...dates, icon: 'groceries', isMinimumAmount: true, isRecurring: true,
    transactionCategoryId: 9, transactionCategoryName: 'Essentials',
    rules: [rule], components: [{ budgetItemId: 11, isExcluded: false }, { budgetItemId: 12, isExcluded: true }],
  };
  const component = (id, name, parentBudgetItemId) => ({ id, name, amount: 100, icon: 'groceries', ...dates, parentBudgetItemId, components: [] });
  const items = [
    budgetItem, component(11, 'My component', 42), component(12, 'Excluded', 10),
    component(13, 'Another parent’s component', 88), component(14, 'Available'),
  ];
  const h = harness({
    'kmlabs.components.reactnative': { InformationHelp: 'InformationHelp' },
    budgetItemFormRules: formRules,
    DescriptionMatchType: { descriptionMatchTypes: [] },
    bankProviderPresentation: { bankProviderPresentation: (name) => ({ label: name }) },
    native: { usePreventRemove() {} },
    budgetPeriodRules: { canonicalBudgetMonth: () => '2026-11' },
    useLoadBoundary: { useLoadBoundary: () => ({}) },
    useLoadRefreshControl: { useLoadRefreshControl: () => null },
    budgetFormatting: { formatCurrency: (value) => 'R' + value, formatLongMonth: () => 'November 2026', monthInputDate: (value) => value },
    budgetIconCatalog: { defaultBudgetIconKey: 'budget', resolveBudgetIcon: () => ({ label: 'Groceries' }) },
    useBudgetsOverviewViewModel: { getBudgetKey: () => '3:2026-11' },
  });
  h.modules.react.useEffect = (callback) => callback();
  h.modules.useBudgetItemFormViewModel = load('../src/features/budgets/viewmodels/useBudgetItemFormViewModel.ts', h.modules);
  const { BudgetItemFormView } = load('../src/features/budgets/presentation/BudgetItemFormView.tsx', h.modules);
  let update;
  let destination;
  const client = {
    createBudgetItem: () => assert.fail('Edit must not create another budget item.'),
    updateBudgetItem: async (id, request) => {
      update = { id, request };
      return { id, name: request.name };
    },
  };
  const navigation = { popTo: (...args) => { destination = args; } };
  const render = (item = budgetItem) => {
    h.reset();
    return BudgetItemFormView({ budget, budgetItem: item, client, items, navigation });
  };
  const details = render();
  assert.equal(details.props.title, 'Edit budget item');
  const fields = find(details, 'TextField');
  assert.equal(fields.find(({ label }) => label === 'Budget item name').value, 'Groceries');
  assert.equal(fields.find(({ label }) => label === 'Budget amount').value, '800');
  assert.match(find(details, 'BudgetSetupField').find(({ label }) => label === 'From').value, /28 Oct/);
  assert.match(find(details, 'BudgetSetupField').find(({ label }) => label === 'To').value, /20 Nov/);
  assert.deepEqual(find(details, 'WizardToggle').map(({ label, enabled }) => [label, enabled]),
    [['Minimum target', true], ['Recurring item', true]]);
  fields.find(({ label }) => label === 'Budget item name').onChangeText('Food shopping');
  action(render(), 'Continue').onPress();

  const matching = render();
  assert.equal(find(matching, 'BudgetSetupField').find(({ label }) => label.startsWith('Category group')).value, 'Essentials');
  assert.ok(find(matching, 'Pressable').some(({ accessibilityLabel }) => accessibilityLabel === 'Edit rule: Groceries rule'));
  assert.equal(find(matching, 'SheetAction').find(({ label }) => label === 'Exclude budget items').hint, 'Excluded');
  find(matching, 'SheetAction').find(({ label }) => label === 'Include budget items').onPress();
  const choices = find(render(), 'BudgetSetupChoice');
  assert.deepEqual(choices.map(({ label }) => label), ['My component', 'Available']);
  assert.equal(choices[0].selected, true);
  choices[1].onPress();
  action(render(), 'Apply').onPress();

  await action(render(), 'Update item').onPress();
  render();
  assert.deepEqual(update, {
    id: 42,
    request: { budgetId: 3, budgetMonth: '2026-11-01', name: 'Food shopping', amount: 800,
      ...dates, icon: 'groceries', isMinimumAmount: true, isRecurring: true, transactionCategoryId: 9,
      rules: [rule], componentBudgetItemIds: [11, 14], excludedComponentBudgetItemIds: [12] },
  });
  assert.deepEqual(destination, ['Overview', { savedItemId: 42, savedItemName: 'Food shopping', itemBudgetKey: '3:2026-11' }]);
  assert.equal(action(render(), 'Update item').disabled, true);
});

test('system-managed and finalized items keep their read-only state in the shared form', () => {
  for (const [isFinalized, isSystemGenerated] of [[true, false], [false, true]]) {
    const h = harness({
      'kmlabs.components.reactnative': { InformationHelp: 'InformationHelp' },
      budgetItemFormRules: formRules,
      native: { usePreventRemove() {} },
      budgetPeriodRules: { canonicalBudgetMonth: () => '2026-11' },
      useLoadBoundary: { useLoadBoundary: () => ({}) },
      useLoadRefreshControl: { useLoadRefreshControl: () => null },
      budgetFormatting: { formatLongMonth: () => 'November 2026' },
      budgetIconCatalog: { defaultBudgetIconKey: 'budget' },
    });
    h.modules.useBudgetItemFormViewModel = load('../src/features/budgets/viewmodels/useBudgetItemFormViewModel.ts', h.modules);
    const { BudgetItemFormView } = load('../src/features/budgets/presentation/BudgetItemFormView.tsx', h.modules);
    const tree = BudgetItemFormView({
      budget: { id: 3, month: '2026-11-01', availableAmount: 2000, periodStartDate: '2026-10-25', periodEndDate: '2026-11-24', isFinalized },
      budgetItem: { id: 42, name: 'Protected item', amount: 800, components: [], rules: [], isSystemGenerated },
      client: {}, navigation: {},
    });
    assert.equal(tree.props.title, 'Edit budget item');
    assert.equal(find(tree, 'EmptyState')[0].title, 'Budget item is read-only');
    assert.equal(action(tree, 'Continue'), undefined);
    assert.equal(action(tree, 'Update item'), undefined);
  }
});
