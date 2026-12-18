import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import * as bank from '../src/shared/components/bankProviderPresentation.ts';
import * as formatting from '../src/features/transactions/viewmodels/transactionFormatting.ts';
import * as ledger from '../src/features/transactions/viewmodels/transactionLedgerPresentation.ts';

const source = '../src/features/transactions/';
function evaluate(path, modules) {
  const js = ts.transpileModule(readFileSync(new URL(source + path, import.meta.url), 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const module = { exports: {} };
  new Function('require', 'module', 'exports', js)((name) => {
    assert.ok(name in modules, `Missing fixture for ${name}`);
    return modules[name];
  }, module, module.exports);
  return module.exports;
}

const transactionActions = evaluate('viewmodels/transactionActions.ts', { './transactionFormatting': formatting });
const jsx = (type, props) => ({ type, props });
const ui = (name) => ({ [name]: name });
const colors = { text: 'text', muted: 'muted', positive: 'positive', error: 'error', softBorder: 'divider' };

function render(record, onNavigate = () => {}) {
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    react: { useState: (value) => [value, () => {}], useRef: (current) => ({ current }) },
    'react-native': { StyleSheet: { create: (styles) => styles, hairlineWidth: 1 }, Text: 'Text', View: 'View' },
    './TransactionSheetAction': ui('TransactionSheetAction'),
    './TransactionMatchPanel': ui('TransactionMatchPanel'),
    '../../../../shared/components/ActionButton': ui('ActionButton'),
    '../../../../shared/components/BankProviderIcon': ui('BankProviderIcon'),
    '../../../../shared/components/bankProviderPresentation': bank,
    '../../../../shared/components/BottomSheet': ui('BottomSheet'),
    '../../../../shared/components/ConfirmationSheet': ui('ConfirmationSheet'),
    '../../../../shared/components/ControlIcon': ui('ControlIcon'),
    '../../../../shared/components/ConfirmationActions': ui('SheetConfirmationAction'),
    '../../../../shared/components/Panel': ui('Panel'),
    '../../../../shared/components/SelectablePanel': ui('SelectablePanel'),
    '../../../../shared/components/SheetAction': ui('SheetAction'),
    '../../../../shared/feedback/FeedbackNotice': ui('FeedbackNotice'),
    '../../../../theme/AppThemeProvider': { useAppTheme: () => ({ colors }) },
    '../../../../theme/layoutTokens': { spacing: { xs: 4, sm: 8, md: 12 }, typography: {} },
    '../../viewmodels/transactionActions': transactionActions,
    '../../viewmodels/transactionFormatting': formatting,
    '../../viewmodels/transactionLedgerPresentation': ledger,
    '../../viewmodels/transactionSplitLoading': {},
    '../../viewmodels/useTransactionActionsViewModel': { useTransactionActionsViewModel: () => ({}) },
    '../../viewmodels/useTransactionRequestState': { useTransactionRequestState: () => ({}) },
  };
  const summary = evaluate('presentation/components/TransactionSummaryCard.tsx', modules);
  const { TransactionActionSheet } = evaluate('presentation/components/TransactionActionSheet.tsx', { ...modules, './TransactionSummaryCard': summary });
  return TransactionActionSheet({ transaction: record, onNavigate, onClose: () => {}, onUpdated: () => {} });
}

function* walk(node) {
  if (Array.isArray(node)) {
    for (const item of node) yield* walk(item);
  } else if (node && typeof node === 'object') {
    if (typeof node.type === 'function') yield* walk(node.type(node.props));
    else {
      yield node;
      yield* walk(node.props?.children);
    }
  }
}

const pick = (root, type) => [...walk(root)].filter((node) => node.type === type);
const texts = (root) => pick(root, 'Text').map((node) => node.props.children);
const actions = (root) => pick(root, 'SheetAction').map(({ props }) => [props.label, props.icon]);
const record = {
  id: 7, provider: 'Capitec', accountNumber: '12340001', date: '2026-05-12T12:00:00Z',
  moneyOut: -21.38, balance: -100, originalDescription: 'Imported merchant', description: 'Imported merchant',
};

test('the shared centered header precedes a themed summary and two grouped action cards', () => {
  const navigated = [];
  const root = render(record, (route, entry) => navigated.push([route, entry]));
  assert.equal(root.type, 'BottomSheet');
  assert.equal(root.props.title, 'Transaction actions');
  assert.equal(root.props.footer, undefined);

  const summary = pick(root, 'TransactionMatchPanel')[0];
  assert.equal(pick(summary, 'BankProviderIcon')[0].props.provider, record.provider);
  assert.deepEqual(texts(summary), ['Capitec Bank', '12 May 2026 · •••• 0001',
    '−' + formatting.formatMoney(21.38), 'Imported description', 'Imported merchant', 'Balance', formatting.formatMoney(-100)]);
  assert.ok(!texts(summary).join(' ').includes(record.accountNumber));
  assert.ok(pick(summary, 'Text').find(({ props }) => props.children === '−' + formatting.formatMoney(21.38)).props.style
    .some((style) => style.color === colors.error));

  assert.deepEqual(pick(root, 'Text').filter(({ props }) => props.accessibilityRole === 'header')
    .map(({ props }) => props.children), ['Manage transaction', 'Activity and details']);
  assert.deepEqual(pick(root, 'Panel').map(actions), [
    [['Split transaction', 'split'], ['Edit description', 'edit'], ['Name transaction', 'edit'], ['Edit category', 'category']],
    [['Override history', 'history'], ['Transaction details', 'info']],
  ]);
  pick(root, 'SheetAction').find(({ props }) => props.label === 'Transaction details').props.onPress();
  assert.deepEqual(navigated, [['Details', record]]);
});

test('optional fields, override actions and split controls stay with the selected transaction', () => {
  const split = render({ ...record, isSplitParent: true, accountNumber: '', fee: -2 });
  assert.deepEqual(pick(split, 'Panel').map(actions), [
    [['Manage split', 'split'], ['Open a split line', 'receipt']],
    [['Override history', 'history'], ['Transaction details', 'info']],
  ]);
  assert.ok(texts(split).includes('Fee'));
  assert.ok(!texts(split).includes('Balance'));
  assert.ok(!texts(split).join(' ').includes('••••'));

  const edited = render({ ...record, nameOverride: 'Custom name', categoryOverride: 'Other' });
  assert.ok(texts(edited).includes('Imported merchant'));
  assert.ok(texts(edited).includes('Custom name'));
  assert.ok(actions(edited).some(([label, icon]) => label === 'Edit transaction name' && icon === 'edit'));
  assert.ok(actions(edited).some(([label, icon]) => label === 'Revert category' && icon === 'undo'));
});
