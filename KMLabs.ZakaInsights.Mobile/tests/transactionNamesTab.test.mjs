import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const path = '../src/features/transactions/presentation/';
const element = (type, props, key) => ({ type, props, key });
const source = (file) => readFileSync(new URL(path + file, import.meta.url), 'utf8');
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node?.props ? [] : [
    ...(node.type === type || node.type?.name === type ? [node.props] : []),
    ...find(node.props.children, type), ...find(node.props.footer, type),
  ];

function load(file, modules) {
  const out = ts.transpileModule(source(file), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const exports = {};
  new Function('require', 'exports', out)((specifier) => {
    const name = specifier.split('/').at(-1);
    return modules[specifier] ?? modules[name] ?? { [name]: name };
  }, exports);
  return exports;
}

test('four tabs share one order, keep the last ledger filter, and replace sibling routes', () => {
  const replacements = [];
  const cachedFilter = { current: undefined };
  const { TransactionTabs } = load('components/TransactionTabs.tsx', {
    'react/jsx-runtime': { jsx: element },
    react: { createContext: () => ({}), useContext: () => cachedFilter },
    native: { useNavigation: () => ({ replace: (...args) => replacements.push(args) }) },
  });
  const filter = { month: '2026-11', sort: { sortBy: 2, direction: 1 } };
  const ledger = TransactionTabs({ active: 'transactions', ledgerFilter: filter }).props;
  assert.deepEqual(ledger.options.map(({ label }) => label), ['Ledger', 'Categories', 'Transfers', 'Names']);
  ledger.onChange('transactions');
  assert.equal(replacements.length, 0);
  ledger.onChange('names');
  const names = TransactionTabs({ active: 'names' }).props;
  names.onChange('transfers');
  TransactionTabs({ active: 'transfers' }).props.onChange('categories');
  TransactionTabs({ active: 'categories' }).props.onChange('transactions');
  assert.equal(names.value, 'names');
  assert.equal(names.options.filter(({ panel }) => panel).length, 1);
  assert.equal(names.options.find(({ value }) => value === 'names').panel.tone, 'info');
  assert.match(names.options.find(({ value }) => value === 'names').panel.message, /original description from your bank statement/);
  assert.deepEqual(replacements, [
    ['TransactionNames'], ['TransferRules'], ['DerivedCategories'], ['Ledger', { filter }],
  ]);
  assert.doesNotMatch(source('screens/TransactionsLedgerView.tsx'), /id: 'names'/);
  assert.match(source('TransactionsNavigator.tsx'), /name="TransactionNames"[^\n]*<TransactionNamesView client=\{client\}/);
});

const savedNames = [
  { id: 7, provider: 'discovery', name: 'Streaming', description: 'DISCOVERY ORIGINAL', applyToFutureTransactions: true },
  { id: 7, provider: 'capitec', name: 'Coffee', description: 'CAPITEC ORIGINAL', applyToFutureTransactions: false },
];

function screen(initialRules = savedNames, overrides = {}) {
  let current = initialRules.map((item) => ({ ...item }));
  let slot = 0;
  const states = [];
  const calls = [];
  const ref = { current: false };
  const client = {
    async updateNameRule(provider, id, draft) { calls.push(['update', provider, id, draft]); },
    async deleteNameRule(provider, id) { calls.push(['delete', provider, id]); },
    ...overrides,
  };
  const { TransactionNamesView } = load('screens/TransactionNamesView.tsx', {
    'react/jsx-runtime': { jsx: element, jsxs: element },
    'react-native': { Text: 'Text', View: 'View', StyleSheet: { create: (value) => value } },
    'kmlabs.components.reactnative': { Pill: 'Pill' },
    react: {
      useCallback: (callback) => callback, useRef: () => ref,
      useState(value) {
        const index = slot++;
        if (!(index in states)) states[index] = value;
        return [states[index], (next) => { states[index] = typeof next === 'function' ? next(states[index]) : next; }];
      },
    },
    native: { usePreventRemove() {} },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { spacing: {}, typography: {} },
    bankProviderPresentation: { bankProviderPresentation: (id) => ({ label: id === 'capitec' ? 'Capitec Bank' : 'Discovery Bank' }) },
    useLoadBoundary: { useLoadBoundary: () => ({
      data: current, refresh() {}, updateData: (update) => { current = update(current); },
    }) },
    useLoadRefreshControl: { useLoadRefreshControl: () => null },
    ConfirmationActions: { SheetConfirmationAction: 'SheetConfirmationAction' },
    LoadController: { classifyLoadFailure: () => 'offline' },
    FeedbackNotice: { FeedbackNotice: 'FeedbackNotice', loadFailureCopy: () => 'Try again.' },
  });
  const render = () => { slot = 0; return TransactionNamesView({ client }); };
  return { render, calls, rules: () => current };
}

test('Names shows both status pills, has no Back button, and clears search back to the full list', () => {
  const { render } = screen();
  const view = render();
  assert.equal(view.props.header.props.onBack, undefined);
  assert.equal(find(view, 'TransactionTabs')[0].active, 'names');
  assert.doesNotMatch(source('screens/TransactionNamesView.tsx'), /When you rename a transaction/);
  assert.deepEqual(find(view, 'Pill').map(({ label, tone }) => [label, tone]), [
    ['Existing only', 'neutral'], ['Existing & future', 'positive'],
  ]);
  const [field] = find(view, 'SearchField');
  field.onChangeText('stream');
  assert.deepEqual(find(render(), 'Pill').map(({ label }) => label), ['Existing & future']);
  field.onChangeText('nomatch');
  assert.equal(find(render(), 'EmptyState')[0].title, 'No matching names');
  find(render(), 'SearchField')[0].onClear();
  assert.equal(find(render(), 'Pill').length, 2);
  const blank = screen([]).render();
  assert.equal(find(blank, 'EmptyState')[0].title, 'No saved names yet');
  assert.equal(find(blank, 'SearchField').length, 0);
});

test('editing a saved name shows its source and only enables Save after a change', async () => {
  const { render, calls, rules } = screen();
  find(render(), 'ActionButton').find(({ accessibilityLabel }) => accessibilityLabel === 'Edit name: Coffee').onPress();
  assert.equal(find(render(), 'BottomSheet')[0].title, 'Edit saved name');
  assert.equal(find(render(), 'NameSource').at(-1).rule.description, 'CAPITEC ORIGINAL');
  assert.equal(find(render(), 'SheetConfirmationAction')[0].confirmDisabled, true);
  let [check] = find(render(), 'SelectablePanel');
  assert.equal(check.selected, false);
  assert.match(check.description, /same description from Capitec Bank/);
  check.onPress();
  assert.equal(find(render(), 'SheetConfirmationAction')[0].confirmDisabled, false);
  find(render(), 'TextField')[0].onChangeText('  Morning coffee  ');
  find(render(), 'SheetConfirmationAction')[0].onConfirm();
  await new Promise((done) => setImmediate(done));
  assert.deepEqual(calls, [['update', 'capitec', 7, { name: 'Morning coffee', applyToFutureTransactions: true }]]);
  assert.deepEqual(rules().map(({ name }) => name), ['Streaming', 'Morning coffee']);
  assert.equal(find(render(), 'BottomSheet').length, 0);
});

test('deletion identifies the original bank description, leaves other providers alone, and retains the item on failure', async () => {
  const failing = screen(savedNames, { deleteNameRule: async () => { throw new Error('offline'); } });
  for (const run of [screen(), failing]) {
    find(run.render(), 'ActionButton').find(({ accessibilityLabel }) => accessibilityLabel === 'Delete name: Coffee').onPress();
    const [sheet] = find(run.render(), 'ConfirmationSheet');
    assert.equal(sheet.title, 'Delete saved name?');
    assert.equal(sheet.danger, true);
    assert.equal(find(sheet.children, 'NameSource')[0].rule.description, 'CAPITEC ORIGINAL');
    assert.ok(find(sheet.children, 'Text').some(({ children }) => typeof children === 'string' && /transactions won’t be deleted/.test(children)));
    sheet.onConfirm();
    await new Promise((done) => setImmediate(done));
    if (run === failing) {
      assert.equal(run.rules().length, 2);
      assert.equal(find(run.render(), 'FeedbackNotice')[0].message, 'Try again.');
    } else {
      assert.deepEqual(run.calls, [['delete', 'capitec', 7]]);
      assert.deepEqual(run.rules().map(({ provider }) => provider), ['discovery']);
    }
  }
});
