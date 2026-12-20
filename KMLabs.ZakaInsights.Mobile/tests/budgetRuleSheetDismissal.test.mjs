import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import * as categoryChoices from '../src/features/transactions/viewmodels/transactionFilterCategories.ts';

const src = readFileSync(new URL('../src/features/budgets/presentation/components/BudgetRuleSheet.tsx', import.meta.url), 'utf8');
const js = ts.transpileModule(src, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
const element = (type, props, key) => ({ type, props, key });
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node || typeof node !== 'object' ? []
    : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type), ...find(node.props.footer, type)];

function editor() {
  let index = 0;
  let closed = 0;
  let mounted = false;
  let latched = false;
  let lastKey;
  const slots = [];
  const model = {
    providers: ['Discovery'], ruleProviders: [], ruleCategory: '', filteredCategories: ['Groceries'],
    ruleName: 'Keep draft', ruleDescription: '', filteredDescriptions: ['COFFEE SHOP', 'GROCERY STORE'], descriptionMatchType: null,
    editingRuleIndex: null, canAddRule: false, rulesState: { data: {} },
    customCategoriesState: { data: [{ id: 1, name: 'Coffee', icon: 'custom-coffee' }] },
    ruleOptions: [{ provider: 'Discovery', categories: ['Groceries'] }],
    setRuleProviders: (providers) => { model.ruleProviders = providers; },
    setRuleCategory: (category) => { model.ruleCategory = category; },
    setRuleDescription: (description) => { model.ruleDescription = description; },
    setDescriptionMatchType: (match) => { model.descriptionMatchType = match; },
  };
  const modules = {
    'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', StyleSheet: { create: (value) => value } },
    react: { useState: (initial) => {
      const id = index++;
      if (!(id in slots)) slots[id] = initial;
      return [slots[id], (value) => { slots[id] = typeof value === 'function' ? value(slots[id]) : value; }];
    } },
    transactionFilterCategories: categoryChoices,
    CategoryIconPreferences: { useCategoryIconPreferences: () => ({ iconFor: () => undefined }) },
    bankProviderPresentation: { bankProviderPresentation: (name) => ({ label: name }) },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { spacing: {}, typography: {} },
    useLoadRefreshControl: { useLoadRefreshControl: () => null },
    DescriptionMatchType: { descriptionMatchTypes: [{ value: 1, label: 'Equals' }, { value: 2, label: 'Contains' }, { value: 3, label: 'Does not contain' }] },
  };
  const exports = {};
  new Function('require', 'exports', js)((path) => {
    const key = path.split('/').at(-1);
    return modules[path] ?? modules[key] ?? { [key]: key };
  }, exports);
  function render() {
    index = 0;
    const view = exports.BudgetRuleSheet({ model, onClose: () => { closed++; } });
    // The shared modal accepts one dismissal per mounted instance; a picker can return to the form.
    if (!mounted || view.key !== lastKey) {
      mounted = true;
      lastKey = view.key;
      latched = false;
    }
    return view;
  }
  function dismiss() {
    const view = render();
    if (latched) return;
    latched = true;
    view.props.onClose();
  }
  return { render, dismiss, model, closed: () => closed };
}

test('close dismisses an untouched rule editor without needing a valid rule', () => {
  const { render, dismiss, closed } = editor();
  assert.equal(find(render(), 'ActionButton')[0].disabled, true);
  dismiss();
  assert.equal(closed(), 1);
});

test('after dismissing a picker, close still dismisses the rule editor', () => {
  const { render, dismiss, model, closed } = editor();
  const choose = (label) => [...find(render(), 'SelectField'), ...find(render(), 'BudgetSetupField')].find((f) => f.label === label).onPress();
  choose('Statement providers');
  find(render(), 'BudgetSetupChoice')[0].onPress();
  dismiss();
  assert.equal(render().props.title, 'Add matching rule');
  assert.equal(closed(), 0);
  assert.deepEqual(model.ruleProviders, []);
  assert.equal(find(render(), 'TextField')[0].value, 'Keep draft');
  choose('Description match');
  dismiss();
  assert.equal(render().props.title, 'Add matching rule');
  dismiss();
  assert.equal(closed(), 1);
});

test('Apply commits the choice and leaves the form dismissible', () => {
  const { render, dismiss, model, closed } = editor();
  find(render(), 'BudgetSetupField').find((f) => f.label === 'Statement providers').onPress();
  find(render(), 'BudgetSetupChoice')[0].onPress();
  find(render(), 'ActionButton').find((a) => a.label === 'Apply').onPress();
  assert.deepEqual(model.ruleProviders, ['Discovery']);
  assert.equal(render().props.title, 'Add matching rule');
  dismiss();
  assert.equal(closed(), 1);
});

test('Equals only selects real imported descriptions, and the search narrows the draft choices', () => {
  const { render, model } = editor();
  model.ruleProviders = ['Discovery'];
  model.ruleCategory = 'Groceries';
  model.descriptionMatchType = 1;
  assert.equal(find(render(), 'TextField').some(({ label }) => label === 'Transaction description (optional)'), false);
  find(render(), 'SelectField').find(({ label }) => label === 'Transaction description (optional)').onPress();
  assert.equal(render().props.subtitle, 'Discovery · Groceries');
  find(render(), 'SearchField')[0].onChangeText('coffee');
  assert.deepEqual(find(render(), 'BudgetSetupChoice').map(({ label }) => label), ['COFFEE SHOP']);
  find(render(), 'BudgetSetupChoice')[0].onPress();
  assert.equal(model.ruleDescription, '');
  find(render(), 'ActionButton').find(({ label }) => label === 'Apply').onPress();
  assert.equal(model.ruleDescription, 'COFFEE SHOP');
  assert.equal(model.descriptionMatchType, 1);
});

test('changing statement category clears an exact description from the old scope', () => {
  const { render, model } = editor();
  model.ruleProviders = ['Discovery'];
  model.ruleCategory = 'Old category';
  model.ruleDescription = 'COFFEE SHOP';
  model.descriptionMatchType = 1;
  find(render(), 'BudgetSetupField').find(({ label }) => label === 'Transaction category (optional)').onPress();
  find(render(), 'TransactionCategoryPickerContent')[0].onSelect('Groceries');
  find(render(), 'ActionButton').find(({ label }) => label === 'Apply').onPress();
  assert.equal(model.ruleCategory, 'Groceries');
  assert.equal(model.ruleDescription, '');
});

test('Contains still allows text rather than requiring an imported description', () => {
  const { render, model } = editor();
  model.ruleProviders = ['Discovery'];
  model.descriptionMatchType = 2;
  assert.equal(find(render(), 'SelectField').some(({ label }) => label === 'Transaction description (optional)'), false);
  find(render(), 'TextField').find(({ label }) => label === 'Transaction description (optional)').onChangeText('COFFEE');
  assert.equal(model.ruleDescription, 'COFFEE');
});

test('bank and custom categories keep distinct scope, selection and artwork', () => {
  const { render, model } = editor();
  model.ruleProviders = ['Discovery'];
  model.filteredCategories = ['Groceries', 'COFFEE'];
  model.ruleCategory = 'Groceries';
  const category = () => find(render(), 'BudgetSetupField').find(({ label }) => label === 'Transaction category (optional)');
  assert.equal(category().description, 'Bank category · Discovery');
  category().onPress();
  const [picker] = find(render(), 'TransactionCategoryPickerContent');
  assert.deepEqual(picker.state.data, {
    bank: [{ name: 'Groceries' }], custom: [{ name: 'Coffee', icon: 'custom-coffee' }],
  });
  assert.equal(picker.selected, 'Groceries');
  picker.onSelect('Coffee');
  assert.equal(model.ruleCategory, 'Groceries');
  find(render(), 'ActionButton').find(({ label }) => label === 'Apply').onPress();
  assert.equal(model.ruleCategory, 'Coffee');
  assert.equal(category().description, 'Custom category');
  assert.equal(category().leading.props.icon, 'custom-coffee');
});

test('Description match provides three explained options and retains the pending draft until Apply', () => {
  const { render, model } = editor();
  model.ruleProviders = ['Discovery'];
  model.ruleDescription = 'COFFEE SHOP';
  model.descriptionMatchType = 1;
  find(render(), 'SelectField').find(({ label }) => label === 'Description match').onPress();
  assert.match(render().props.subtitle, /COFFEE SHOP/);
  const options = find(render(), 'BudgetSetupChoice');
  assert.equal(options.length, 3);
  assert.equal(options.every((option) => option.description), true);
  options.find(({ label }) => label === 'Contains').onPress();
  assert.equal(model.descriptionMatchType, 1);
  find(render(), 'ActionButton').find(({ label }) => label === 'Apply').onPress();
  assert.equal(model.descriptionMatchType, 2);
  assert.equal(model.ruleDescription, 'COFFEE SHOP');
});
