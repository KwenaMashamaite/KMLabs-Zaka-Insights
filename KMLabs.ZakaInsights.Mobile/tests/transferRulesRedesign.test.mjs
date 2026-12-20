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
