import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { bankProviderPresentation } from '../src/shared/components/bankProviderPresentation.ts';
import * as ledger from '../src/features/transactions/viewmodels/transactionLedgerPresentation.ts';
import { formatMoney } from '../src/features/transactions/viewmodels/transactionFormatting.ts';
import { transferMatchPresentation } from '../src/features/transactions/viewmodels/transferMatchPresentation.ts';

const read = (path) => readFileSync(new URL('../src/features/' + path, import.meta.url), 'utf8');
const jsx = (type, props) => typeof type === 'function' ? type(props) : { type, props };
const colors = { positive: 'money in', error: 'money out', text: 'text', muted: 'muted', surfaceRaised: 'raised' };

function load(path, imports = {}) {
  const js = ts.transpileModule(read(path), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const output = {};
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (style) => style }, useWindowDimensions: () => ({ fontScale: 1 }) },
    AppThemeProvider: { useAppTheme: () => ({ themeMode: 'dark', colors }) },
    layoutTokens: { radius: {}, spacing: {}, typography: {} },
    bankProviderPresentation: { bankProviderPresentation },
    transactionLedgerPresentation: ledger,
    transactionFormatting: { formatMoney },
    transferMatchPresentation: { transferMatchPresentation },
    ...imports,
  };
  new Function('require', 'exports', js)((name) => {
    const key = name.split('/').at(-1);
    return modules[name] ?? modules[key] ?? { [key]: key };
  }, output);
  return output;
}

const row = load('transactions/presentation/components/LedgerTransactionRow.tsx');
const records = load('budgets/viewmodels/budgetTransactionLedgerRecord.ts');
const { BudgetTransactionList } = load('budgets/presentation/components/BudgetTransactionList.tsx', {
  LedgerTransactionRow: row, budgetTransactionLedgerRecord: records,
});
const transaction = { description: 'Payment 1', name: 'Groceries', category: 'Food', provider: 'Capitec',
  accountNumber: '123456789', amount: -200, isMoneyIn: false, date: '2026-10-23T00:00:00Z' };

function find(node, type) {
  if (Array.isArray(node)) return node.flatMap((entry) => find(entry, type));
  if (node == null || typeof node !== 'object') return [];
  return [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];
}

test('Budget renders the Ledger card and opens the exact source record from the arrow', () => {
  const clicked = [];
  const registered = [];
  const ledgerRecord = {
    ...transaction, id: 19, originalDescription: transaction.description, originalCategory: transaction.category,
    nameOverride: transaction.name, moneyOut: Math.abs(transaction.amount), isSplitParent: false, isMatchedInternalTransfer: false,
  };
  const budget = BudgetTransactionList({
    transactions: [{ ...transaction, ledgerTransaction: ledgerRecord }],
    onOpen: (record) => clicked.push(record), registerRow: (...args) => registered.push(args),
  });
  const main = row.LedgerTransactionRow({ transaction: ledgerRecord, showDate: true, onPress() {} });
  const [target] = find(budget, 'Pressable');
  const [ledgerTarget] = find(main, 'Pressable');
  assert.deepEqual(find(target.children, 'Text'), find(ledgerTarget.children, 'Text'));
  assert.deepEqual(find(target.children, 'TransactionCategoryBadge'), find(ledgerTarget.children, 'TransactionCategoryBadge'));
  assert.deepEqual(find(target.children, 'ControlIcon').map(({ name }) => name), ['chevron-right']);
  assert.equal(find(budget, 'BankProviderIcon')[0].provider, 'Capitec');
  assert.equal(target.accessibilityRole, 'button');
  target.onPress();
  assert.deepEqual(clicked, [ledgerRecord]);
  target.ref(null);
  assert.deepEqual(registered, [[ledger.ledgerRowKey(ledgerRecord), null]]);
  assert.ok(find(budget, 'Text').some(({ children }) => children === 'Capitec Bank · •••• 6789'));
  assert.ok(!JSON.stringify(budget).includes(transaction.description));
  assert.ok(!JSON.stringify(budget).includes(transaction.accountNumber));
});

test('legacy budget rows and those without a usable ledger identity remain read-only', () => {
  const trees = BudgetTransactionList({
    transactions: [transaction, { ...transaction, ledgerTransaction: { provider: 'Capitec', id: 0 } }],
    onOpen: () => assert.fail('Should not open an unresolved transaction'),
  });
  assert.equal(find(trees, 'Panel').length, 2);
  assert.equal(find(trees, 'Pressable').length, 0);
  assert.equal(find(trees, 'ControlIcon').length, 0);
});

test('Budget retains incoming/outgoing signs, theme colours and fallback metadata without inventing unavailable fields', () => {
  const budget = BudgetTransactionList({ transactions: [transaction, {
    ...transaction, provider: 'Discovery', name: null, description: '', category: '', accountNumber: null,
    isMoneyIn: true, amount: 35, date: 'unknown',
  }] });
  const [out, incoming] = find(budget, 'Panel');
  const [outAmount] = find(out.children, 'Text').filter(({ children }) => Array.isArray(children) && children[0] === '−');
  const [inAmount] = find(incoming.children, 'Text').filter(({ children }) => Array.isArray(children) && children[0] === '+');
  assert.equal(outAmount.children.join(''), '−' + formatMoney(200));
  assert.equal(inAmount.children.join(''), '+' + formatMoney(35));
  assert.equal(outAmount.style[1].color, colors.error);
  assert.equal(inAmount.style[1].color, colors.positive);
  assert.deepEqual(find(incoming.children, 'Text').map(({ children }) => children), [
    'Discovery Bank', ['+', formatMoney(35)], 'Transaction',
  ]);
  assert.equal(find(incoming.children, 'TransactionCategoryBadge')[0].category, 'Uncategorised');
  assert.equal(find(BudgetTransactionList({ transactions: [] }), 'EmptyState')[0].title, 'No matching transactions');
});

test('Budget routes the existing transaction menu locally and reloads the originating item', () => {
  const view = read('budgets/presentation/BudgetItemDetailView.tsx');
  const navigator = read('budgets/presentation/BudgetNavigator.tsx');
  assert.match(view, /onOpen=\{transactionSheet.open\}/);
  assert.match(view, /<TransactionActionSheet/);
  assert.match(view, /transactionSheet.launch/);
  assert.match(view, /onClose=\{\(\) => transactionSheet\.close\(\)\} onUpdated=\{refreshAfterTransactionAction\}/);
  assert.match(view, /refreshAfterMutation\(\)/);
  assert.match(view, /<Screen key=\{transactionReturnRevision\}/);
  assert.match(view, /useTransactionChangeListener\(routeKey, refreshAfterTransactionAction, refreshAfterTransactionAction\)/);
  assert.match(view, /navigation.push\(route, \{ transaction, originRouteKey: routeKey, split \}\)/);
  for (const [name, component] of [
    ['Details', 'TransactionDetailsView'], ['OverrideHistory', 'OverrideHistoryView'], ['EditName', 'EditTransactionNameView'],
    ['EditDescription', 'EditTransactionDescriptionView'], ['ChangeCategory', 'ChangeTransactionCategoryView'], ['Split', 'SplitTransactionView'],
  ]) {
    assert.match(navigator, new RegExp('name="' + name + '"[^\n]+<' + component));
  }
  assert.doesNotMatch(navigator, /BudgetTransactionDetail/);
});
