import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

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
    ruleName: 'Keep draft', ruleDescription: '', filteredDescriptions: [], descriptionMatchType: null,
    editingRuleIndex: null, canAddRule: false, rulesState: { data: {} },
    setRuleProviders: (providers) => { model.ruleProviders = providers; },
  };
  const modules = {
    'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', StyleSheet: { create: (value) => value } },
    react: { useState: (initial) => {
      const id = index++;
      if (!(id in slots)) slots[id] = initial;
      return [slots[id], (value) => { slots[id] = typeof value === 'function' ? value(slots[id]) : value; }];
    } },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { spacing: {}, typography: {} },
    DescriptionMatchType: { descriptionMatchTypes: [] },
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
  const choose = (label) => find(render(), 'SelectField').find((f) => f.label === label).onPress();
  choose('Providers');
  find(render(), 'SelectablePanel')[0].onPress();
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

test('Done applies the choice and leaves the form dismissible', () => {
  const { render, dismiss, model, closed } = editor();
  find(render(), 'SelectField').find((f) => f.label === 'Providers').onPress();
  find(render(), 'SelectablePanel')[0].onPress();
  find(render(), 'ActionButton').find((a) => a.label === 'Done').onPress();
  assert.deepEqual(model.ruleProviders, ['Discovery']);
  assert.equal(render().props.title, 'Add matching rule');
  dismiss();
  assert.equal(closed(), 1);
});
