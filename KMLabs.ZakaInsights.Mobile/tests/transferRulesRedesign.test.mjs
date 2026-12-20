import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { groupAccountsByBankAndType } from '../src/features/accounts/viewmodels/accountPortfolio.ts';
import { canPairTransferAccounts } from '../src/features/transactions/viewmodels/personalTransferDraft.ts';
import { builtInTransferGuidance, builtInTransferName, transferRuleMatchesSearch, transferStatementPattern } from '../src/features/transactions/viewmodels/transferRuleFormatting.ts';

const account = (provider, kind, name, accountNumber) => ({ provider, kind, name, accountNumber });
const source = account('Discovery', 3, 'Holiday Savings', '3085');
const choices = [
  source,
  account('Discovery', 2, 'Credit card', '3806'),
  account('Discovery', 1, 'Current account', '2320'),
  account('Capitec', 1, 'Main account', '7489'),
  account('Capitec', 2, 'Credit card', '8467'),
];
const summarize = (groups) => groups.map(({ bank, sections }) => [bank, sections.map(({ title }) => title)]);

test('the picker groups by bank and orders only matching Transaction, Credit and Savings sections', () => {
  assert.deepEqual(summarize(groupAccountsByBankAndType(choices, '')), [
    ['Capitec Bank', ['Transaction', 'Credit']], ['Discovery Bank', ['Transaction', 'Credit', 'Savings']],
  ]);
  assert.deepEqual(summarize(groupAccountsByBankAndType(choices, 'savings')), [['Discovery Bank', ['Savings']]]);
  assert.deepEqual(summarize(groupAccountsByBankAndType(choices, '7489')), [['Capitec Bank', ['Transaction']]]);
  assert.deepEqual(groupAccountsByBankAndType(choices, 'missing'), []);
});

test('same-bank and different-bank destination choices exclude the source and preserve the API rules', () => {
  assert.deepEqual(summarize(groupAccountsByBankAndType(choices.filter((choice) => canPairTransferAccounts(source, choice, 0)), '')), [
    ['Discovery Bank', ['Transaction', 'Credit']],
  ]);
  assert.deepEqual(summarize(groupAccountsByBankAndType(choices.filter((choice) => canPairTransferAccounts(source, choice, 1)), '')), [
    ['Capitec Bank', ['Transaction', 'Credit']],
  ]);
});

test('built-in panel copy is verbatim and unknown built-in names and patterns remain server-driven', () => {
  assert.equal(builtInTransferGuidance, 'These rules are read-only. Choose which ones to use in Transfer settings.');
  assert.equal(builtInTransferName({ key: 'capitec-account-transfer', name: 'Banking app account transfer' }), 'Banking app transfers');
  assert.equal(builtInTransferName({ key: 'unknown', name: 'Another rule' }), 'Another rule');
  assert.equal(transferStatementPattern('Money out: Bank transfer'), 'Bank transfer');
});

test('personal-rule search matches the displayed name, provider and masked account digits', () => {
  const rule = { name: 'Holiday top-up', sourceProvider: 'Discovery', destinationProvider: 'Capitec',
    sourceAccountNumber: '000003085', destinationAccountNumber: '98767489', type: 1 };
  for (const term of ['top-up', 'CAPITEC', '7489', 'between banks']) assert.equal(transferRuleMatchesSearch(rule, term), true);
  assert.equal(transferRuleMatchesSearch(rule, '98767489'), false);
});

test('part one uses the existing Level 1 panel and keeps only one active creation or picker sheet', () => {
  const source = (path) => readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');
  const view = source('features/transactions/presentation/screens/TransferRulesView.tsx');
  const wizard = source('features/transactions/presentation/screens/PersonalTransferForm.tsx');
  const navigator = source('features/transactions/presentation/TransactionsNavigator.tsx');
  assert.match(view, /label: 'Built-in rules', panel: \{\s*tone: 'info', message: builtInTransferGuidance/);
  assert.doesNotMatch(view, /<FeedbackNotice title="System rules are read-only"/);
  assert.match(wizard, /if \(picker\) return \(\s*<BottomSheet/);
  assert.match(wizard, /label="Use account" disabled=\{!chosenAccount\} onPress=\{applyAccount\}/);
  assert.doesNotMatch(wizard, /<TransactionSheetSelection|formatAmount/);
  assert.match(navigator, /name="TransferRuleForm" options=\{\{ presentation: 'transparentModal'/);
  for (const [file, code] of [
    ['Transfers.tsx', view], ['Form.tsx', wizard], ['Navigator.tsx', navigator],
    ['Cards.tsx', source('features/transactions/presentation/components/TransferRuleCards.tsx')],
  ]) {
    const result = ts.transpileModule(code, { fileName: file, reportDiagnostics: true,
      compilerOptions: { jsx: ts.JsxEmit.ReactJSX, target: ts.ScriptTarget.ESNext, module: ts.ModuleKind.ESNext } });
    assert.deepEqual(result.diagnostics, [], file);
  }
});

test('part two uses masked account summaries and a single destructive confirmation', () => {
  const source = (name) => readFileSync(new URL('../src/features/transactions/presentation/' + name, import.meta.url), 'utf8');
  const form = source('screens/PersonalTransferForm.tsx');
  const detail = source('screens/TransferRulesView.tsx');
  const field = source('components/TransferRuleField.tsx');
  assert.match(field, /maskedPortfolioNumber\(account.accountNumber\)/);
  assert.match(field, /<BankProviderIcon provider=\{account.provider\}/);
  assert.match(form, /accessibilityLabel="Back to accounts"/);
  assert.match(form, /label="Existing transactions"/);
  assert.match(form, /label="Future imports"/);
  assert.doesNotMatch(form, /cancelLabel="Cancel"|cancelLabel="Back"/);
  assert.match(detail, /<BottomSheet visible=\{confirming\} title="Delete rule\?"/);
  assert.match(detail, /<TransferAccountRoute rule=\{detail.rule\}/);
  assert.match(detail, /<SheetConfirmationAction danger busy=\{busy\} confirmLabel="Delete rule"/);
  const result = ts.transpileModule(field, { fileName: 'TransferRuleField.tsx', reportDiagnostics: true,
    compilerOptions: { jsx: ts.JsxEmit.ReactJSX, target: ts.ScriptTarget.ESNext, module: ts.ModuleKind.ESNext } });
  assert.deepEqual(result.diagnostics, []);
});

test('transaction picker keeps draft selections until Use transaction and saves only the confirmed pair', async () => {
  const helpers = await import('../src/features/transactions/viewmodels/personalTransferDraft.ts');
  const portfolio = await import('../src/features/accounts/viewmodels/accountPortfolio.ts');
  const app = readFileSync(new URL('../src/features/transactions/presentation/screens/PersonalTransferForm.tsx', import.meta.url), 'utf8');
  const code = ts.transpileModule(app, { fileName: 'PersonalTransferForm.tsx',
    compilerOptions: { jsx: ts.JsxEmit.ReactJSX, target: ts.ScriptTarget.ESNext, module: ts.ModuleKind.CommonJS } }).outputText;
  const source = { provider: 'Discovery', accountNumber: '46723805', name: 'Holiday Savings', kind: 3 };
  const to = { provider: 'Discovery', accountNumber: '46724096', name: 'Emergency Savings', kind: 3 };
  const outgoing = { ...source, id: 10, description: 'Transfer to Emergency Savings', category: 'Transfer',
    date: '2026-12-12', moneyOut: 34994.17 };
  const alternative = { ...outgoing, id: 11, description: 'Another outgoing transfer' };
  const incoming = { ...to, id: 20, description: 'Transfer from Holiday Savings', category: 'Transfer',
    date: '2026-12-12', moneyIn: 34994.17 };
  const rule = { id: 7, type: 0, name: 'Savings top-up', sourceProvider: source.provider, sourceAccountNumber: source.accountNumber,
    destinationProvider: to.provider, destinationAccountNumber: to.accountNumber, sourceDescription: outgoing.description,
    destinationDescription: incoming.description, sourceCategory: 'Transfer', destinationCategory: 'Transfer',
    applyToExistingTransactions: true, applyToFutureTransactions: true };
  const saves = [];
  const client = { queryTransactions: async ([{ filter }]) => ({ transactions: filter.flow === 2 ? [outgoing, alternative] : [incoming] }),
    savePersonalTransferRule: async (id, request) => { saves.push({ id, request }); } };
  const hooks = [];
  let cursor = 0;
  const element = (type, props) => ({ type, props });
  const useState = (initial) => {
    const index = cursor++;
    if (!(index in hooks)) hooks[index] = typeof initial === 'function' ? initial() : initial;
    return [hooks[index], (next) => { hooks[index] = typeof next === 'function' ? next(hooks[index]) : next; }];
  };
  const mocks = {
    react: { useState, useEffect() {}, useCallback: (fn) => fn, useRef: (current) => {
      const index = cursor++;
      return hooks[index] ??= { current };
    } },
    'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
    'react-native': { Pressable: 'Pressable', View: 'View', Text: 'Text', StyleSheet: { create: (styles) => styles } },
    '@react-navigation/native': { usePreventRemove() {} },
    '../../viewmodels/personalTransferDraft': helpers,
    '../../../accounts/viewmodels/accountPortfolio': portfolio,
    '../../viewmodels/transactionFormatting': { formatDate: (value) => value },
  };
  const require = (path) => mocks[path] ?? new Proxy({
    useLoadBoundary: () => ({ data: [source, to] }),
    useAppTheme: () => ({ colors: {} }),
    typography: {}, spacing: {},
  }, { get: (target, key) => target[key] ?? key });
  const compiled = { exports: {} };
  new Function('require', 'module', 'exports', code)(require, compiled, compiled.exports);
  const draw = () => {
    cursor = 0;
    return compiled.exports.PersonalTransferForm({ client, rule, onBack() {}, onSaved() {} });
  };
  function find(node, check) {
    if (Array.isArray(node)) return node.map((child) => find(child, check)).find(Boolean);
    if (!node || typeof node !== 'object') return undefined;
    if (check(node)) return node;
    return Object.values(node.props ?? {}).map((child) => find(child, check)).find(Boolean);
  }
  const action = (node, label) => find(node, (item) => item.type === 'ActionButton' && item.props.label === label);
  const field = (node) => find(node, (item) => item.type === 'TransferRuleField' && item.props.accessibilityValue?.startsWith('Money out,'));
  const choice = (node) => find(node, (item) => item.type === 'FilterChoiceRow' && item.props.label === alternative.description);

  action(draw(), 'Continue').props.onPress();
  await new Promise(setImmediate);
  assert.equal(field(draw()).props.value, outgoing.description);
  field(draw()).props.onPress();
  let picker = draw();
  assert.equal(picker.props.title, 'Money out');
  assert.doesNotMatch(JSON.stringify(picker.props.children[1]), /34994\.17|moneyOut|moneyIn/);
  choice(picker).props.onPress();
  picker = draw();
  assert.equal(choice(picker).props.selected, true);
  picker.props.onClose();
  assert.equal(field(draw()).props.value, outgoing.description);
  field(draw()).props.onPress();
  choice(draw()).props.onPress();
  action(draw(), 'Use transaction').props.onPress();
  assert.equal(field(draw()).props.value, alternative.description);
  assert.equal(action(draw(), 'Save rule').props.disabled, false);
  action(draw(), 'Save rule').props.onPress();
  await new Promise(setImmediate);
  assert.equal(saves.length, 1);
  assert.equal(saves[0].id, 7);
  assert.equal(saves[0].request.sourceTransactionId, 11);
  assert.equal(saves[0].request.destinationTransactionId, 20);
  assert.equal(saves[0].request.applyToFutureTransactions, true);
});
