import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import * as splitDraft from '../src/features/transactions/viewmodels/transactionSplitDraft.ts';

const jsx = (type, props) => ({ type, props });
const evaluate = (path, overrides = {}) => {
  const source = readFileSync(new URL('../src/features/transactions/presentation/' + path, import.meta.url), 'utf8');
  const js = ts.transpileModule(source, {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const exports = {};
  const fixtures = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { StyleSheet: { create: (styles) => styles, hairlineWidth: 1 }, Text: 'Text', View: 'View',
      Pressable: 'Pressable', RefreshControl: 'RefreshControl' },
    react: { useState: (value) => [value, () => {}], useEffect() {}, useRef: (current) => ({ current }) },
    'kmlabs.components.reactnative': { InformationHelp: 'InformationHelp' },
    useFocusedBack: { useFocusedBack() {} },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { radius: {}, spacing: {}, typography: {} },
    transactionFormatting: { formatMoney: (value) => 'R ' + value.toFixed(2) },
    transactionLedgerPresentation: { ledgerAmount: () => ({ direction: 'out', amount: 100 }) },
    transactionSplitDraft: splitDraft,
    TransactionChanges: { useTransactionChanges: () => ({ refreshOrigin() {} }) },
    ...overrides,
  };
  new Function('require', 'exports', js)((path) => {
    const key = path.split('/').at(-1);
    return fixtures[path] ?? fixtures[key] ?? { [key]: key };
  }, exports);
  return exports;
};

function find(node, type) {
  if (Array.isArray(node)) return node.flatMap((value) => find(value, type));
  if (!node || typeof node !== 'object') return [];
  return [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];
}

const parent = { id: 1, provider: 'Bank A', description: 'Original purchase' };
const lines = splitDraft.initialSplitLines({ description: 'Line', category: 'Food' }, 100);

test('the overview uses the parent card, grouped Split lines and a Back-only Save footer', () => {
  const balance = splitDraft.splitBalance(lines, 100);
  const { SplitTransactionView } = evaluate('screens/SplitTransactionView.tsx', {
    useSplitTransactionViewModel: { useSplitTransactionViewModel: () => ({
      parent, children: lines, balance, parentAmount: 100, canSave: true, clearWriteFailure() {},
    }) },
  });
  let backs = 0;
  const root = SplitTransactionView({ transaction: parent, navigation: { goBack() { backs++; } } });
  assert.equal(find(root, 'TransactionSummaryCard')[0].transaction, parent);
  assert.equal(find(root, 'Panel').length, 1);
  assert.equal(find(root, 'Pressable').length, 2);
  assert.ok(find(root, 'ActionButton').some(({ label, icon }) => label === 'Add line' && icon === 'plus'));
  assert.equal(find(root.props.footer, 'SplitAllocationStatus')[0].balance, balance);
  assert.deepEqual(find(root.props.footer, 'ActionButton').map(({ label }) => label), ['Save split']);
  root.props.header.props.onBack();
  assert.equal(backs, 1);
});

test('Add and Edit show the parent and allocation, with no Cancel or stale Apply action', () => {
  const { SplitLineEditor } = evaluate('components/SplitLineEditor.tsx');
  let applies = 0;
  const props = { parent, parentAmount: 100, lines, choices: { bank: [{ name: 'Food' }], custom: [] }, lineFits: () => true,
    onBack() {}, onConfirm() { applies++; }, onOpenFullSplit() {} };
  for (const [mode, line, title, action] of [
    ['add', { ...splitDraft.newSplitLine('new'), amount: '' }, 'Add split line', 'Add line'],
    ['edit', lines[0], 'Edit split line', 'Apply line'],
  ]) {
    const root = SplitLineEditor({ ...props, mode, line });
    assert.equal(root.props.header.props.title, title);
    assert.equal(root.props.header.props.subtitle, undefined);
    assert.equal(find(root, 'TransactionSummaryCard')[0].transaction, parent);
    assert.equal(find(root.props.footer, 'SplitAllocationStatus')[0].balance.remainingCents, 0);
    const [button, ...others] = find(root.props.footer, 'ActionButton');
    assert.equal(others.length, 0);
    assert.equal(button.label, action);
    assert.equal(button.disabled, true);
    button.onPress();
  }
  assert.equal(applies, 0);
});

test('adding through the editor stages a valid line, while Back discards an unconfirmed line', () => {
  let changes = [];
  let backs = 0;
  const state = [];
  let next = 0;
  const fixtures = {
    react: { useState(initial) {
      const index = next++;
      if (!(index in state)) state[index] = initial;
      return [state[index], (value) => { state[index] = typeof value === 'function' ? value(state[index]) : value; }];
    } },
  };
  const { SplitLineEditor } = evaluate('components/SplitLineEditor.tsx', fixtures);
  const initial = { ...splitDraft.newSplitLine('new'), amount: '' };
  const render = () => {
    next = 0;
    return SplitLineEditor({ mode: 'add', line: initial, lines, parent, parentAmount: 100, choices: { bank: [{ name: 'Food' }], custom: [] },
      lineFits: () => true, onConfirm: (line) => changes.push(line), onBack: () => { backs++; }, onOpenFullSplit() {} });
  };
  let root = render();
  root.props.header.props.onBack();
  assert.equal(backs, 1);
  assert.deepEqual(changes, []);
  const [description, amount] = find(root, 'TextField');
  description.onChangeText('New line');
  amount.onChangeText('10,00');
  find(root, 'ProviderCategorySelector')[0].onChange('Food');
  root = render();
  const button = find(root.props.footer, 'ActionButton')[0];
  assert.equal(button.disabled, false);
  assert.equal(find(root.props.footer, 'SplitAllocationStatus')[0].balance.remainingCents, -1000);
  button.onPress();
  assert.deepEqual(changes, [{ key: 'new', description: 'New line', category: 'Food', amount: '10,00' }]);
});

test('Back from the overview’s Add line editor returns to the split; only one confirmed line is staged', () => {
  const state = [];
  const refs = [];
  let stateIndex = 0;
  let refIndex = 0;
  let backs = 0;
  const staged = [];
  const { SplitTransactionView } = evaluate('screens/SplitTransactionView.tsx', {
    react: {
      useState(initial) {
        const index = stateIndex++;
        if (!(index in state)) state[index] = initial;
        return [state[index], (value) => { state[index] = value; }];
      },
      useRef(initial) { return refs[refIndex++] ??= { current: initial }; },
      useEffect() {},
    },
    useSplitTransactionViewModel: { useSplitTransactionViewModel: () => ({
      parent, children: lines, balance: splitDraft.splitBalance(lines, 100), parentAmount: 100,
      canSave: true, clearWriteFailure() {}, addChild(line) { staged.push(line); return true; },
    }) },
  });
  function render() {
    stateIndex = 0;
    refIndex = 0;
    return SplitTransactionView({ transaction: parent, navigation: { goBack() { backs++; } } });
  }

  const startAdd = () => find(render(), 'ActionButton').find(({ label }) => label === 'Add line').onPress();
  startAdd();
  const unconfirmed = render();
  assert.equal(unconfirmed.type, 'SplitLineEditor');
  assert.equal(unconfirmed.props.mode, 'add');
  unconfirmed.props.onBack();
  assert.equal(render().type, 'Screen');
  assert.equal(backs, 0);
  assert.deepEqual(staged, []);

  startAdd();
  const confirmed = render();
  const valid = { ...confirmed.props.line, description: 'New child', category: 'Food', amount: '20' };
  confirmed.props.onConfirm(valid);
  confirmed.props.onConfirm(valid);
  assert.deepEqual(staged, [valid]);
  assert.equal(render().type, 'Screen');
});
