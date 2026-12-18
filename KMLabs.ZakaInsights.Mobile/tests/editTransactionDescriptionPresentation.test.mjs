import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { saveTransactionDescription } from '../src/features/transactions/viewmodels/transactionDescriptionOperations.ts';

const root = '../src/features/transactions/';
const compile = (path) => ts.transpileModule(readFileSync(new URL(root + path, import.meta.url), 'utf8'), {
  compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
}).outputText;
const modelCode = compile('viewmodels/useEditTransactionDescriptionViewModel.ts');
const screenCode = compile('presentation/screens/EditTransactionDescriptionView.tsx');
const jsx = (type, props) => ({ type, props });
const transaction = { id: 3, provider: 'Example Bank', description: 'Original purchase', category: 'Food', categoryOverride: 'Groceries' };

function arrange(record = transaction) {
  const state = [], refs = [], writes = [], publishes = [];
  let stateIndex = 0, refIndex = 0, backs = 0;
  const request = { run: async (operation) => operation(new AbortController().signal), isLoading: false };
  const ui = {
    react: {
      useState(initial) {
        const index = stateIndex++;
        if (!(index in state)) state[index] = initial;
        return [state[index], (value) => { state[index] = value; }];
      },
      useRef(initial) { return refs[refIndex++] ??= { current: initial }; },
      useCallback: (fn) => fn,
      useEffect() {},
    },
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { StyleSheet: { create: (styles) => styles, hairlineWidth: 1 }, View: 'View', Text: 'Text', Pressable: 'Pressable' },
    useTransactionRequestState: { useTransactionRequestState: () => request },
    transactionDescriptionOperations: { saveTransactionDescription },
    LoadController: { classifyLoadFailure: (error) => error },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { spacing: {}, typography: {} },
    TransactionChanges: { useTransactionChanges: () => ({ publish: (...values) => publishes.push(values) }) },
  };
  function evaluate(js) {
    const exports = {};
    new Function('require', 'exports', js)((path) => {
      const key = path.split('/').at(-1);
      return ui[path] ?? ui[key] ?? { [key]: key };
    }, exports);
    return exports;
  }
  const model = evaluate(modelCode);
  ui.useEditTransactionDescriptionViewModel = model;
  const screen = evaluate(screenCode);
  const client = {
    updateDescriptionOverride: async (provider, id, body) => {
      writes.push([provider, id, body]);
      return { ...record, descriptionOverride: body.description };
    },
  };
  return {
    writes, publishes, get backs() { return backs; },
    render() {
      stateIndex = refIndex = 0;
      return screen.EditTransactionDescriptionView({
        transaction: record, client, navigation: { goBack() { backs++; } }, originRouteKey: 'transactions',
      });
    },
  };
}

function find(node, type) {
  if (Array.isArray(node)) return node.flatMap((child) => find(child, type));
  if (!node || typeof node !== 'object') return [];
  return [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];
}
const radios = (tree) => find(tree, 'Pressable').filter(({ accessibilityRole }) => accessibilityRole === 'radio');
const settle = () => new Promise((resolve) => setImmediate(resolve));

test('the shared card keeps the original description and category; Back replaces Cancel', () => {
  const setup = arrange();
  const tree = setup.render();
  const summary = find(tree, 'TransactionSummaryCard')[0];
  assert.equal(summary.transaction, transaction);
  assert.equal(summary.descriptionLabel, 'Original description');
  assert.equal(summary.currentCategory, 'Groceries');
  assert.equal(summary.categoryPlacement, 'inline');
  assert.equal(tree.props.footer.props.label, 'Save description');
  assert.equal(tree.props.footer.props.disabled, true);
  assert.deepEqual(radios(tree).map(({ accessibilityLabel, accessibilityState }) => [accessibilityLabel, accessibilityState.checked]),
    [['This transaction only', true], ['All matching transactions', false]]);
  tree.props.header.props.onBack();
  assert.equal(setup.backs, 1);
});

test('unchanged and blank drafts make no write; selection and save preserve matching scope', async () => {
  const setup = arrange();
  let tree = setup.render();
  tree.props.footer.props.onPress();
  find(tree, 'TextField')[0].onChangeText('  Original purchase ');
  tree = setup.render();
  assert.equal(tree.props.footer.props.disabled, true);
  find(tree, 'TextField')[0].trailing.props.onPress();
  radios(tree)[1].onPress();
  tree = setup.render();
  assert.equal(find(tree, 'TextField')[0].value, '');
  assert.equal(tree.props.footer.props.disabled, true);
  tree.props.footer.props.onPress();
  assert.deepEqual(setup.writes, []);
  find(tree, 'TextField')[0].onChangeText('  Broadband  ');
  tree = setup.render();
  assert.deepEqual(radios(tree).map(({ accessibilityState }) => accessibilityState.checked), [false, true]);
  assert.equal(tree.props.footer.props.disabled, false);
  tree.props.footer.props.onPress();
  tree.props.footer.props.onPress();
  await settle();
  assert.deepEqual(setup.writes, [['Example Bank', 3, { description: 'Broadband', applyToMatchingTransactions: true }]]);
  assert.equal(setup.publishes[0][0], 'transactions');
  assert.equal(setup.backs, 1);
});

test('turning matching scope on and then off restores the disabled save state', () => {
  const setup = arrange({ ...transaction, descriptionOverride: 'Broadband' });
  let tree = setup.render();
  assert.equal(find(tree, 'TextField')[0].value, 'Broadband');
  assert.equal(tree.props.footer.props.disabled, true);
  radios(tree)[1].onPress();
  tree = setup.render();
  assert.equal(tree.props.footer.props.disabled, false);
  radios(tree)[0].onPress();
  assert.equal(setup.render().props.footer.props.disabled, true);
});
