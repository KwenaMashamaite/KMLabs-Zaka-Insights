import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { toggleHelp } from '../src/features/settings/presentation/SettingsHelpFormats.ts';

const source = readFileSync(new URL('../src/features/transactions/presentation/screens/ChangeTransactionCategoryView.tsx', import.meta.url), 'utf8');
const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
const jsx = (type, props) => ({ type, props });
const transaction = {
  description: 'Store purchase', originalDescription: 'Store purchase',
  provider: 'Example Bank', accountNumber: '1234', date: '2026-01-01', category: 'Groceries',
};

function render(transaction, viewModel = {}) {
  const exports = {};
  const imports = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    react: { useEffect: () => {}, useRef: (current) => ({ current }) },
    'kmlabs.components.reactnative': { SettingRow: 'SettingRow' },
    'react-native': { StyleSheet: { create: (styles) => styles }, Text: 'Text', View: 'View', Pressable: 'Pressable' },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { spacing: {}, typography: {} },
    transactionFormatting: { formatDate: () => '1 Jan', formatMoney: () => 'R 2' },
    transactionLedgerPresentation: {
      ledgerAccountSuffix: () => '1234', ledgerAmount: () => ({ direction: 'out', amount: 2 }),
      transactionAmountColor: () => 'red',
    },
    SettingsHelpFormats: { toggleHelp },
    useChangeTransactionCategoryViewModel: { useChangeTransactionCategoryViewModel: () => ({ categoryOptions: [], ...viewModel }) },
    TransactionChanges: { useTransactionChanges: () => ({ publish() {} }) },
  };
  new Function('require', 'exports', js)((id) => {
    if (Object.hasOwn(imports, id)) return imports[id];
    const name = id.split('/').at(-1);
    return imports[name] ?? { [name]: name };
  }, exports);
  return exports.ChangeTransactionCategoryView({ transaction, navigation: {}, client: {} });
}

function find(tree, type) {
  if (Array.isArray(tree)) return tree.flatMap((n) => find(n, type));
  if (!tree || typeof tree !== 'object') return [];
  return [...(tree.type === type ? [tree.props] : []), ...find(tree.props.children, type)];
}

test('the transaction card contains the current category and only shows the original description if distinct', () => {
  const allText = (tree) => find(tree, 'Text').map(({ children }) => children);
  const unchanged = render(transaction);
  const unchangedCard = { type: 'Card', props: find(unchanged, 'TransactionMatchPanel')[0] };
  assert.equal(allText(unchanged).filter((value) => value === 'Store purchase').length, 1);
  assert.ok(allText(unchangedCard).includes('Groceries'));
  assert.ok(!allText(unchangedCard).includes('Original description'));
  const amended = render({ ...transaction, descriptionOverride: 'My supplies', categoryOverride: 'Office' });
  const card = { type: 'Card', props: find(amended, 'TransactionMatchPanel')[0] };
  for (const value of ['My supplies', 'Original description', 'Store purchase', 'Current category', 'Office']) {
    assert.ok(allText(card).includes(value), value);
  }
});

test('both independent checkboxes use standard on/off help and preserve their individual callbacks', () => {
  const calls = [];
  const tree = render(transaction, {
    applyToMatching: true, applyToFuture: false,
    setApplyToMatching: (value) => calls.push(['existing', value]),
    setApplyToFuture: (value) => calls.push(['future', value]),
  });
  const choices = find(tree, 'Panel')[0].children;
  assert.equal(choices.length, 2);
  for (const [index, node] of choices.entries()) {
    const row = node.type(node.props);
    assert.equal(row.type, 'SettingRow');
    assert.deepEqual(row.props.information.blocks.map(({ title }) => title), ['When this setting is on', 'When this setting is off']);
    assert.equal(row.props.children.props.accessibilityRole, 'checkbox');
    assert.equal(row.props.children.props.accessibilityState.checked, index === 0);
    row.props.children.props.onPress();
  }
  assert.deepEqual(calls, [['existing', false], ['future', true]]);
});
