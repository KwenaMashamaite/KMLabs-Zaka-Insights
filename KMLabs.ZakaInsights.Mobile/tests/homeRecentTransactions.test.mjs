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

function load(path, mode, imports = {}) {
  const js = ts.transpileModule(read(path), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const output = {};
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (style) => style } },
    'react-native-svg': { __esModule: true, default: 'Svg', Path: 'Path' },
    AppThemeProvider: { useAppTheme: () => ({ themeMode: mode, colors }) },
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

function find(node, type) {
  if (Array.isArray(node)) return node.flatMap((entry) => find(entry, type));
  if (node == null || typeof node !== 'object') return [];
  return [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];
}

for (const mode of ['light', 'dark']) {
  test(mode + ' Home Recent activity renders the ledger card without adding an action', () => {
    const row = load('transactions/presentation/components/LedgerTransactionRow.tsx', mode);
    const { HomeRecentPanel } = load('home/presentation/HomeFinancialPanels.tsx', mode, { LedgerTransactionRow: row });
    const transaction = {
      id: 15, provider: 'Capitec', nameOverride: 'Groceries', description: 'Original store name',
      category: 'Uncategorised', categoryOverride: 'Food', accountNumber: '123456789',
      date: '2026-12-17T00:00:00Z', moneyOut: 200, parentTransactionId: 2,
      isMatchedInternalTransfer: true, isMatchedCrossBankTransfer: false,
    };
    const home = HomeRecentPanel({
      state: { data: [transaction], failure: null, activity: 'idle' }, onRetry: () => {},
    });
    const main = row.LedgerTransactionRow({ transaction, showDate: true, onPress: () => {} });
    const [homeCard] = find(home, 'Panel');
    const [ledgerCard] = find(main, 'Panel');
    assert.equal(find(home, 'Panel').length, 1);
    assert.deepEqual(homeCard.style, ledgerCard.style);
    assert.deepEqual(find(homeCard.children, 'Text'), find(ledgerCard.children, 'Text'));
    assert.deepEqual(find(homeCard.children, 'TransactionCategoryBadge'), find(ledgerCard.children, 'TransactionCategoryBadge'));
    assert.deepEqual(find(ledgerCard.children, 'ControlIcon').map(({ name }) => name), ['chevron-right']);
    assert.equal(find(homeCard.children, 'ControlIcon').length, 0);
    assert.equal(find(home, 'Pressable').length, 0);
    assert.equal(find(home, 'BankProviderIcon')[0].provider, transaction.provider);
    const rows = find(homeCard.children, 'Text');
    assert.equal(rows[0].children, 'Capitec Bank · •••• 6789');
    assert.equal(rows[1].children.join(''), '−' + formatMoney(200));
    assert.equal(rows[1].style[0].textAlign, 'right');
    assert.equal(rows[2].children, 'Groceries');
    assert.equal(find(home, 'TransactionCategoryBadge')[0].category, 'Food');
    assert.ok(rows.some(({ children }) => children === 'Matched inter-account transfer'));
    assert.equal(find(home, 'Svg').length, 1);
    assert.ok(rows.some(({ children }) => children === 'Split item'));
    assert.ok(!JSON.stringify(home).includes(transaction.accountNumber));
    assert.ok(!JSON.stringify(home).includes(transaction.description));
  });
}

test('a blank name still displays the effective description and retains ledger-only balance and press behavior', () => {
  const { LedgerTransactionRow } = load('transactions/presentation/components/LedgerTransactionRow.tsx', 'light');
  const ref = {};
  let opens = 0;
  const tree = LedgerTransactionRow({
    transaction: { id: 9, provider: 'Discovery', nameOverride: '  ', descriptionOverride: 'Corrected description',
      description: 'Imported description', category: '', date: '2026-12-17', moneyIn: 90, balance: 230 },
    showBalance: true, rowRef: ref, onPress: () => opens++,
  });
  const [card] = find(tree, 'Pressable');
  assert.equal(card.ref, ref);
  card.onPress();
  assert.equal(opens, 1);
  const rows = find(card.children, 'Text');
  assert.equal(rows[1].children.join(''), '+' + formatMoney(90));
  assert.equal(rows[2].children, 'Corrected description');
  assert.equal(rows[3].children.join(''), 'Balance · ' + formatMoney(230));
  assert.equal(find(card.children, 'Svg').length, 0);
});

test('non-date ledger sort shows the transaction date and available balance on one divided metadata row', () => {
  const { LedgerTransactionRow } = load('transactions/presentation/components/LedgerTransactionRow.tsx', 'dark');
  const record = { id: 1, provider: 'Capitec', description: 'Salary deposit', category: 'Salary',
    date: '2026-12-19T00:00:00Z', moneyIn: 61319.84, balance: 431297.02 };
  const card = LedgerTransactionRow({ transaction: record, showDate: true, showBalance: true, compactSortMetadata: true, onPress() {} });
  const rows = find(card, 'View').filter(({ style }) => Array.isArray(style) && style[0]?.justifyContent === 'space-between');
  assert.equal(rows.length, 1);
  const [date, balance] = find(rows[0].children, 'Text');
  assert.equal(date.children, '19 Dec 2026');
  assert.equal(balance.children.join(''), 'Balance ' + formatMoney(record.balance));
  assert.equal(balance.style[1].textAlign, 'right');
  const multipleAccounts = LedgerTransactionRow({ transaction: record, showDate: true, compactSortMetadata: true, onPress() {} });
  assert.ok(!find(multipleAccounts, 'Text').some(({ children }) => Array.isArray(children) && children[0] === 'Balance '));
});
