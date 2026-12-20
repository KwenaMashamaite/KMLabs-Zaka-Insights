import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { categoryPickerHasSelection, partitionFilterCategories } from '../src/features/transactions/viewmodels/transactionFilterCategories.ts';

const choices = partitionFilterCategories(['Groceries', 'Transport'], [{ name: 'Airtime', icon: 'custom-airtime' }]);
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
    bankProviderPresentation: { bankProviderPresentation: (provider) => ({ label: provider }) },
    transactionFilterCategories: { categoryPickerHasSelection },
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
      provider: 'Example Bank', choices, disabled: false, valueWhenEmpty: 'Choose a category',
      onChange: (value) => select.push(value),
    });
    return all(type, tree);
  }
  return { find, select };
}

test('transaction provider picker uses both category tabs inside a single sheet and only Use category in the footer', () => {
  const { find } = createPicker();
  find('SelectField')[0].onPress();
  assert.equal(find('BottomSheet')[0].title, 'Choose a category');
  const [content] = find('TransactionCategoryPickerContent');
  assert.equal(content.bankGuidance, 'Categories available from Example Bank.');
  assert.equal(content.allowAny, undefined);
  assert.deepEqual(content.choices.bank.map(({ name }) => name), ['Groceries', 'Transport']);
  assert.deepEqual(content.choices.custom, [{ name: 'Airtime', icon: 'custom-airtime' }]);
  assert.deepEqual(find('ActionButton').map(({ label, disabled }) => [label, disabled]), [['Use category', true]]);
});

test('closing the sheet discards an unconfirmed category; confirming a global custom category applies it', () => {
  const { find, select } = createPicker();
  find('SelectField')[0].onPress();
  find('TransactionCategoryPickerContent')[0].onSelect('Groceries');
  assert.equal(find('ActionButton')[0].disabled, false);
  find('BottomSheet')[0].onClose();
  assert.equal(find('BottomSheet').length, 0);
  assert.deepEqual(select, []);
  find('SelectField')[0].onPress();
  assert.equal(find('TransactionCategoryPickerContent')[0].selected, undefined);
  assert.equal(find('ActionButton')[0].disabled, true);
  find('TransactionCategoryPickerContent')[0].onSelect('Airtime');
  find('ActionButton')[0].onPress();
  assert.deepEqual(select, ['Airtime']);
  assert.equal(find('BottomSheet').length, 0);
});
