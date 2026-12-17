import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { filterProviderCategories } from '../src/features/transactions/viewmodels/transactionCategoryOperations.ts';

function createPicker() {
  const source = readFileSync(new URL('../src/features/transactions/presentation/components/ProviderCategorySelector.tsx', import.meta.url), 'utf8');
  const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const output = {};
  const state = [];
  let index;
  const jsx = (type, props) => ({ type, props });
  const select = [];
  const stubs = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    react: { useState(initial) {
      const slot = index++;
      if (!(slot in state)) state[slot] = initial;
      return [state[slot], (value) => { state[slot] = value; }];
    } },
    'react-native': { StyleSheet: { create: (value) => value }, Text: 'Text', View: 'View' },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { spacing: {}, typography: {} },
    transactionCategoryOperations: { filterProviderCategories },
  };
  new Function('require', 'exports', js)((id) => {
    if (Object.hasOwn(stubs, id)) return stubs[id];
    const name = id.split('/').at(-1);
    return stubs[name] ?? { [name]: name };
  }, output);
  function all(type, node) {
    if (Array.isArray(node)) return node.flatMap((child) => all(type, child));
    if (!node || typeof node !== 'object') return [];
    return [...(node.type === type ? [node.props] : []), ...all(type, node.props.children), ...all(type, node.props.footer)];
  }
  function find(type) {
    index = 0;
    const tree = output.ProviderCategorySelector({
      provider: 'Example Bank', options: ['Groceries', 'Transport'],
      disabled: false, valueWhenEmpty: 'Choose a category', onChange: (value) => select.push(value),
    });
    return all(type, tree);
  }
  return { find, select };
}

test('the provider appears in the sheet header, not in the options, and only Use category appears in the footer', () => {
  const { find } = createPicker();
  find('SelectField')[0].onPress();
  assert.equal(find('BottomSheet')[0].subtitle, 'Categories available for Example Bank.');
  assert.deepEqual(find('SelectablePanel').map(({ label, description }) => [label, description]),
    [['Groceries', undefined], ['Transport', undefined]]);
  assert.deepEqual(find('ActionButton').map(({ label, disabled }) => [label, disabled]), [['Use category', true]]);
});

test('closing the sheet discards an unconfirmed category and search; confirming applies the category', () => {
  const { find, select } = createPicker();
  find('SelectField')[0].onPress();
  find('SearchField')[0].onChangeText('gro');
  assert.deepEqual(find('SelectablePanel').map(({ label }) => label), ['Groceries']);
  find('SelectablePanel')[0].onPress();
  assert.equal(find('ActionButton')[0].disabled, false);
  find('BottomSheet')[0].onClose();
  assert.equal(find('BottomSheet').length, 0);
  assert.deepEqual(select, []);
  find('SelectField')[0].onPress();
  assert.equal(find('SearchField')[0].value, '');
  assert.equal(find('ActionButton')[0].disabled, true);
  find('SelectablePanel').find(({ label }) => label === 'Transport').onPress();
  find('ActionButton')[0].onPress();
  assert.deepEqual(select, ['Transport']);
  assert.equal(find('BottomSheet').length, 0);
});
