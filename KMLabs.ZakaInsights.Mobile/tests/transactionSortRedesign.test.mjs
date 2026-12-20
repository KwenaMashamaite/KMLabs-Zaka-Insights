import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import * as ledger from '../src/features/transactions/viewmodels/transactionLedgerPresentation.ts';
import { sortLedgerTransactions } from '../src/features/transactions/viewmodels/sortLedgerTransactions.ts';

const source = readFileSync(new URL('../src/features/transactions/presentation/components/TransactionSortSheet.tsx', import.meta.url), 'utf8');
const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
const jsx = (type, props) => ({ type, props });
function find(node, type) {
  if (Array.isArray(node)) return node.flatMap((child) => find(child, type));
  if (!node || typeof node !== 'object') return [];
  return [...(node.type === type ? [node.props] : []), ...find(node.props?.children, type), ...find(node.props?.footer, type)];
}
function harness(sort, singleAccount) {
  let index = 0;
  const slots = [], events = [];
  const imports = {
    react: { useState(value) {
      const key = index++;
      if (!(key in slots)) slots[key] = typeof value === 'function' ? value() : value;
      return [slots[key], (next) => { slots[key] = typeof next === 'function' ? next(slots[key]) : next; }];
    } },
    'react/jsx-runtime': { jsx, jsxs: jsx },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (s) => s, hairlineWidth: 1 } },
    AppThemeProvider: { useAppTheme: () => ({ colors: { muted: 'muted', text: 'text', informationText: 'accent', softBorder: 'border' } }) },
    SessionActivity: { useSessionInteraction: () => () => {} },
    layoutTokens: { typography: {}, spacing: {} },
    transactionLedgerPresentation: ledger,
  };
  const out = {};
  new Function('require', 'exports', js)((name) => {
    const key = name.split('/').at(-1);
    return imports[name] ?? imports[key] ?? { [key]: key };
  }, out);
  const render = () => { index = 0; return out.TransactionSortSheet({
    sort, singleAccount, onClose: () => events.push('close'), onConfirm: (value) => events.push(value),
  }); };
  return { render, events };
}
const choice = (tree, label) => find(tree, 'Pressable').find(({ accessibilityLabel }) => accessibilityLabel === label);
const dir = (tree) => find(tree, 'SegmentedTabs')[0];

test('the sort sheet uses one divided illustrated radio group and contextual directions', () => {
  const { render, events } = harness({ sortBy: 1, direction: 2 }, false);
  let tree = render();
  assert.equal(find(tree, 'Panel').length, 1);
  assert.deepEqual(find(tree, 'Pressable').map(({ accessibilityLabel }) => accessibilityLabel),
    ['Date', 'Description', 'Amount', 'Category', 'Money in', 'Money out', 'Fees', 'Balance', 'Money flow']);
  assert.deepEqual(find(tree, 'AppArtwork').map(({ name }) => name),
    ['calendar', 'receipt', 'wallet', 'category', 'moneyIn', 'moneyOut', 'bankFees', 'balance', 'transactions']);
  assert.equal(choice(tree, 'Balance').disabled, true);
  assert.equal(choice(tree, 'Balance').accessibilityHint, 'Select one account to sort by balance.');
  assert.equal(choice(tree, 'Date').accessibilityState.checked, true);
  assert.deepEqual(dir(tree).options.map(({ label }) => label), ['Newest first', 'Oldest first']);
  choice(tree, 'Description').onPress();
  tree = render();
  assert.equal(choice(tree, 'Description').accessibilityState.checked, true);
  assert.deepEqual(dir(tree).options.map(({ label }) => label), ['A to Z', 'Z to A']);
  assert.equal(dir(tree).value, '1');
  dir(tree).onChange('2');
  choice(render(), 'Amount').onPress();
  tree = render();
  assert.deepEqual(dir(tree).options.map(({ label }) => label), ['Highest first', 'Lowest first']);
  assert.equal(dir(tree).value, '2');
  choice(tree, 'Category').onPress();
  assert.deepEqual(dir(render()).options.map(({ label }) => label), ['A to Z', 'Z to A']);
  choice(render(), 'Money flow').onPress();
  tree = render();
  assert.deepEqual(dir(tree).options.map(({ label }) => label), ['Money in first', 'Money out first']);
  assert.equal(dir(tree).value, '2');
  choice(tree, 'Description').onPress();
  assert.equal(dir(render()).value, '2'); // keeps the user's in-sheet choice
  assert.equal(events.length, 0);
  const [apply] = find(render(), 'ActionButton');
  assert.equal(apply.label, 'Apply sort');
  apply.onPress();
  assert.deepEqual(events, [{ sortBy: 2, direction: 2 }]);
});

test('balance is selectable for one account and opening/canceling preserves the applied sort', () => {
  const applied = { sortBy: 7, direction: 1 };
  const { render, events } = harness(applied, true);
  let tree = render();
  assert.equal(choice(tree, 'Balance').disabled, false);
  assert.equal(choice(tree, 'Balance').accessibilityState.checked, true);
  assert.equal(dir(tree).value, '1');
  dir(tree).onChange('2');
  assert.equal(dir(render()).value, '2');
  tree.props.onClose();
  assert.deepEqual(events, ['close']);
  assert.deepEqual(applied, { sortBy: 7, direction: 1 });
  assert.equal(harness(applied, false).render().props.title, 'Sort transactions');
});

test('toolbar labels and accessible text describe the actual applied field and direction', () => {
  assert.equal(ledger.ledgerSortLabel({ sortBy: 1, direction: 2 }), 'Newest first');
  assert.equal(ledger.ledgerSortLabel({ sortBy: 1, direction: 1 }), 'Oldest first');
  assert.equal(ledger.ledgerSortLabel({ sortBy: 7, direction: 2 }), 'Balance ↓');
  assert.equal(ledger.ledgerSortLabel({ sortBy: 2, direction: 1 }), 'Description A–Z');
  assert.equal(ledger.ledgerSortLabel({ sortBy: 3, direction: 2 }), 'Category Z–A');
  assert.equal(ledger.ledgerSortLabel({ sortBy: 9, direction: 1 }), 'Money in first');
  assert.equal(ledger.ledgerSortLabel({ sortBy: 9, direction: 2 }), 'Money out first');
  assert.equal(ledger.ledgerSortAccessibilityLabel({ sortBy: 7, direction: 2 }), 'Sort transactions, Balance, highest first');
});

test('amount and flow sorts follow the presented amount/flow, even with zero and missing fields', () => {
  const rows = [
    { id: 1, date: '2026-12-01', moneyIn: 0, moneyOut: 200 },
    { id: 2, date: '2026-12-02', moneyIn: 50, moneyOut: 0 },
    { id: 3, date: '2026-12-03', moneyIn: 0, moneyOut: 0, fee: 8 },
    { id: 4, date: '2026-12-04', moneyIn: null, moneyOut: null, fee: null },
    { id: 5, date: '2026-12-05', moneyIn: 0, moneyOut: 0 },
  ];
  const ordered = (sortBy, direction) => sortLedgerTransactions(rows, { sortBy, direction }).map(({ id }) => id);
  assert.deepEqual(ordered(8, 2), [1, 2, 3, 5, 4]);
  assert.deepEqual(ordered(8, 1), [5, 3, 2, 1, 4]);
  assert.deepEqual(ordered(9, 1).slice(0, 3), [2, 3, 1]);
  assert.deepEqual(ordered(9, 2).slice(0, 3), [3, 1, 2]);
  assert.deepEqual(rows.map(({ id }) => id), [1, 2, 3, 4, 5]);
});
