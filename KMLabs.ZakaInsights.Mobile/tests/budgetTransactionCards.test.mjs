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
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (style) => style } },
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
const { BudgetTransactionList } = load('budgets/presentation/components/BudgetTransactionList.tsx', { LedgerTransactionRow: row });
const transaction = { description: 'Payment 1', name: 'Groceries', category: 'Food', provider: 'Capitec',
  accountNumber: '123456789', amount: -200, isMoneyIn: false, date: '2026-10-23T00:00:00Z' };

function find(node, type) {
  if (Array.isArray(node)) return node.flatMap((entry) => find(entry, type));
  if (node == null || typeof node !== 'object') return [];
  return [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];
}

test('Budget uses the same rendered content and provider badge as Transactions but has no tap affordance', () => {
  let opens = 0;
  const onPress = () => opens++;
  const budget = BudgetTransactionList({ transactions: [transaction] });
  const main = row.LedgerTransactionRow({
    transaction: { ...transaction, nameOverride: transaction.name, moneyOut: transaction.amount },
    showDate: true, onPress,
  });
  const [panel] = find(budget, 'Panel');
  const [target] = find(main, 'Pressable');
  assert.deepEqual(find(panel.children, 'Text'), find(target.children, 'Text'));
  assert.deepEqual(find(panel.children, 'TransactionCategoryBadge'), find(target.children, 'TransactionCategoryBadge'));
  assert.deepEqual(find(target.children, 'ControlIcon').map(({ name }) => name), ['chevron-right']);
  assert.equal(find(budget, 'BankProviderIcon')[0].provider, 'Capitec');
  assert.equal(find(budget, 'Pressable').length, 0);
  assert.equal(find(budget, 'ControlIcon').length, 0);
  assert.equal(panel.children.props.accessibilityRole, undefined);
  assert.equal(panel.children.props.onPress, undefined);
  assert.equal(target.accessibilityRole, 'button');
  target.onPress();
  assert.equal(opens, 1);
  assert.ok(find(budget, 'Text').some(({ children }) => children === 'Capitec Bank · •••• 6789'));
  assert.equal(find(budget, 'TransactionCategoryBadge')[0].category, 'Food');
  assert.ok(!JSON.stringify(budget).includes(transaction.description));
  assert.ok(!JSON.stringify(budget).includes(transaction.accountNumber));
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
  assert.equal(find(BudgetTransactionList({ transactions: [] }), 'FeedbackNotice')[0].title, 'No matching transactions');
});

test('Budget no longer registers a per-transaction detail screen', () => {
  assert.match(read('budgets/presentation/BudgetItemDetailView.tsx'), /<BudgetTransactionList transactions=\{model\.transactions\.data \?\? \[\]\} \/>/);
  assert.doesNotMatch(read('budgets/presentation/BudgetNavigator.tsx'), /BudgetTransactionDetail/);
  assert.doesNotMatch(read('budgets/presentation/BudgetNavigation.ts'), /BudgetTransactionDetail/);
});
