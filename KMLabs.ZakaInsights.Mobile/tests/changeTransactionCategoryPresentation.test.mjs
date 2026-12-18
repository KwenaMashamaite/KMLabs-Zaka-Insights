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
    'kmlabs.components.reactnative': { InformationHelp: 'InformationHelp' },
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
  return exports.ChangeTransactionCategoryView({ transaction, navigation: { goBack() {} }, client: {} });
}

function find(tree, type) {
  if (Array.isArray(tree)) return tree.flatMap((n) => find(n, type));
  if (!tree || typeof tree !== 'object') return [];
  return [...(tree.type === type ? [tree.props] : []), ...find(tree.props.children, type)];
}

test('the Current category is shown in the shared card and Back replaces the redundant exit button', () => {
  const unchanged = render(transaction);
  const summary = find(unchanged, 'TransactionSummaryCard')[0];
  assert.equal(summary.transaction, transaction);
  assert.equal(summary.currentCategory, 'Groceries');
  const amended = render({ ...transaction, categoryOverride: 'Office' });
  assert.equal(find(amended, 'TransactionSummaryCard')[0].currentCategory, 'Office');
  assert.equal(typeof unchanged.props.header.props.onBack, 'function');
  assert.equal(unchanged.props.footer.props.label, 'Save category');
  assert.equal(unchanged.props.footer.props.disabled, true);
});

test('Save is disabled on open and the handler also rejects an unchanged draft', async () => {
  let writes = 0;
  const disabled = render(transaction, { canSave: false, save: async () => { writes++; } });
  assert.equal(disabled.props.footer.props.disabled, true);
  disabled.props.footer.props.onPress();
  assert.equal(writes, 0);
  const enabled = render(transaction, { canSave: true, save: async () => { writes++; } });
  assert.equal(enabled.props.footer.props.disabled, false);
  enabled.props.footer.props.onPress();
  assert.equal(writes, 1);
});

test('scope toggles keep individual help and callbacks and explain the selected scope', () => {
  const calls = [];
  const tree = render(transaction, {
    applyToMatching: true, applyToFuture: false,
    setApplyToMatching: (value) => calls.push(['existing', value]),
    setApplyToFuture: (value) => calls.push(['future', value]),
  });
  const choices = find(tree, 'Panel')[0].children.filter((node) => typeof node.type === 'function');
  assert.equal(choices.length, 2);
  for (const [index, node] of choices.entries()) {
    const row = node.type(node.props);
    const help = find(row, 'InformationHelp')[0];
    assert.deepEqual(help.document.blocks.map(({ title }) => title), ['When this setting is on', 'When this setting is off']);
    const toggle = find(row, 'Toggle')[0];
    assert.equal(toggle.value, index === 0);
    toggle.onValueChange(index !== 0);
  }
  assert.deepEqual(calls, [['existing', false], ['future', true]]);
  assert.ok(find(tree, 'Text').some(({ children }) => children === 'Applies to this transaction and existing matches.'));
  assert.ok(find(render(transaction), 'Text').some(({ children }) => children === 'Only this transaction will change.'));
});
