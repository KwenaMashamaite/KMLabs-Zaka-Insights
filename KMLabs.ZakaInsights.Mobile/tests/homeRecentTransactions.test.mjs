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
    assert.deepEqual(homeCard.children.props.children, ledgerCard.children.props.children);
    assert.equal(find(home, 'Pressable').length, 0);
    assert.equal(find(home, 'BankProviderIcon')[0].provider, transaction.provider);
    const rows = find(home, 'Text');
    assert.ok(rows.some(({ children }) => children === 'Food · Capitec Bank · •••• 6789'));
    assert.ok(rows.some(({ children }) => children === 'Matched inter-account transfer'));
    assert.ok(rows.some(({ children }) => children === 'Split item'));
    assert.ok(!JSON.stringify(home).includes(transaction.accountNumber));
  });
}
