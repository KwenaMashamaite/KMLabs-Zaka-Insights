import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { toggleHelp } from '../src/features/settings/presentation/SettingsHelpFormats.ts';

const source = readFileSync(new URL('../src/features/transactions/presentation/screens/EditTransactionNameView.tsx', import.meta.url), 'utf8');
const js = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
}).outputText;
const jsx = (type, props) => ({ type, props });
const transaction = { id: 42, provider: 'Example Bank', nameOverride: 'Household internet' };

function harness(record = transaction) {
  const effects = [];
  const state = [];
  const refs = [];
  const writes = [];
  const refreshes = [];
  let stateIndex = 0;
  let refIndex = 0;
  let backCount = 0;
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    react: {
      useState(initial) {
        const index = stateIndex++;
        if (!(index in state)) state[index] = initial;
        return [state[index], (value) => { state[index] = value; }];
      },
      useRef(initial) {
        const index = refIndex++;
        return refs[index] ??= { current: initial };
      },
      useEffect: (effect) => effects.push(effect),
    },
    '@react-navigation/native': { usePreventRemove() {} },
    'kmlabs.components.reactnative': { InformationHelp: 'InformationHelp' },
    'react-native': { StyleSheet: { create: (styles) => styles, hairlineWidth: 1 }, Text: 'Text', View: 'View' },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { spacing: {}, typography: {} },
    LoadController: { classifyLoadFailure: (error) => error },
    FeedbackNotice: { FeedbackNotice: 'FeedbackNotice', loadFailureCopy: (error) => error.message },
    SettingsHelpFormats: { toggleHelp },
    TransactionChanges: { useTransactionChanges: () => ({ refreshOrigin: (route) => refreshes.push(route) }) },
  };
  const exports = {};
  new Function('require', 'exports', js)((path) => {
    const name = path.split('/').at(-1);
    return modules[path] ?? modules[name] ?? { [name]: name };
  }, exports);
  const client = { updateName: async (provider, id, request) => { writes.push([provider, id, request]); } };
  const onBack = () => { backCount++; };
  return {
    writes, refreshes, get backCount() { return backCount; },
    render() {
      stateIndex = 0;
      refIndex = 0;
      const tree = exports.EditTransactionNameView({ client, transaction: record, onBack, originRouteKey: 'ledger' });
      for (const effect of effects.splice(0)) effect();
      return tree;
    },
  };
}

function find(node, type) {
  if (Array.isArray(node)) return node.flatMap((child) => find(child, type));
  if (!node || typeof node !== 'object') return [];
  if (typeof node.type === 'function') return find(node.type(node.props), type);
  return [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];
}

test('Name transaction uses the shared summary and Back, with Save name as the sole footer action', () => {
  const h = harness();
  const tree = h.render();
  assert.equal(find(tree, 'TransactionSummaryCard')[0].transaction, transaction);
  assert.equal(tree.props.footer.props.label, 'Save name');
  assert.equal(tree.props.footer.props.disabled, true);
  assert.ok(find(tree, 'Text').some(({ children }) => children === 'Only this transaction will be named.'));
  assert.deepEqual(find(tree, 'InformationHelp').map(({ subject, document }) => [
    subject, document.blocks.map(({ title }) => title),
  ]), [
    ['Existing transactions', ['When this setting is on', 'When this setting is off']],
    ['Future imports', ['When this setting is on', 'When this setting is off']],
  ]);
  tree.props.header.props.onBack();
  assert.equal(h.backCount, 1);
  assert.deepEqual(h.writes, []);
});

test('an unchanged or whitespace-only name cannot save, but a meaningful name edit can', async () => {
  const h = harness();
  let tree = h.render();
  find(tree, 'TextField')[0].onChangeText('  Household internet  ');
  tree = h.render();
  assert.equal(tree.props.footer.props.disabled, true);
  tree.props.footer.props.onPress();
  find(tree, 'TextField')[0].onChangeText('   ');
  find(tree, 'Toggle')[0].onValueChange(true);
  tree = h.render();
  assert.equal(tree.props.footer.props.disabled, true);
  tree.props.footer.props.onPress();
  assert.deepEqual(h.writes, []);
  find(tree, 'TextField')[0].onChangeText('  Home fibre  ');
  tree = h.render();
  assert.equal(tree.props.footer.props.disabled, false);
  tree.props.footer.props.onPress();
  tree.props.footer.props.onPress();
  await Promise.resolve();
  assert.deepEqual(h.writes, [[transaction.provider, transaction.id, {
    name: 'Home fibre', applyToMatchingTransactions: true, applyToFutureTransactions: false,
  }]]);
  assert.deepEqual(h.refreshes, ['ledger']);
  h.render();
  assert.equal(h.backCount, 1);
});

test('a scope change is actionable for an existing name and undoing it disables Save again', () => {
  const h = harness();
  let tree = h.render();
  find(tree, 'Toggle')[1].onValueChange(true);
  tree = h.render();
  assert.equal(tree.props.footer.props.disabled, false);
  assert.ok(find(tree, 'Text').some(({ children }) => children === 'Applies to this transaction and matching future imports.'));
  find(tree, 'Toggle')[1].onValueChange(false);
  assert.equal(h.render().props.footer.props.disabled, true);

  const unnamed = harness({ ...transaction, nameOverride: undefined });
  const newName = unnamed.render();
  assert.equal(newName.props.header.props.title, 'Name transaction');
  assert.equal(find(newName, 'TextField')[0].value, '');
  find(newName, 'Toggle')[1].onValueChange(true);
  assert.equal(unnamed.render().props.footer.props.disabled, true);
});
