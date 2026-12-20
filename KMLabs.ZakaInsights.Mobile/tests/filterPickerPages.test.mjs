import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const jsx = (type, props) => ({ type, props });
const find = (node, type) => Array.isArray(node) ? node.flatMap((item) => find(item, type))
  : !node || typeof node !== 'object' ? []
    : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type), ...find(node.props.footer, type)];

function load(path, definitions) {
  const js = ts.transpileModule(readFileSync(new URL('../src/' + path + '.tsx', import.meta.url), 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const output = {};
  new Function('require', 'exports', js)((specifier) => {
    const key = specifier.split('/').at(-1);
    return definitions[specifier] ?? definitions[key] ?? { [key]: key };
  }, output);
  return output[path.split('/').at(-1)];
}

const definitions = {
  'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
  'react-native': { View: 'View', Text: 'Text', StyleSheet: { create: (styles) => styles },
    useWindowDimensions: () => ({ width: 375, fontScale: 1 }) },
  layoutTokens: { spacing: {}, typography: {} },
  ConfirmationActions: { SheetConfirmationAction: "SheetConfirmationAction" },
  AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
};

test('one picker sheet reports selected choices and dismisses after selection, not on cancel', () => {
  const ChoiceSheet = load('shared/components/FilterChoiceSheet', definitions);
  const events = [];
  const tree = ChoiceSheet({ title: 'Choose provider', value: null,
    options: [{ value: null, label: 'All providers' }, { value: 'Bank', label: 'Bank' }],
    onChange: (value) => events.push(value), onClose: () => events.push('close') });
  assert.equal(find(tree, 'BottomSheet').length, 1);
  assert.deepEqual(find(tree, 'SelectablePanel').map(({ selected }) => selected), [true, false]);
  find(tree, 'BottomSheet')[0].onClose();
  assert.deepEqual(events, ['close']);
  find(tree, 'SelectablePanel')[1].onPress();
  assert.deepEqual(events, ['close', 'Bank', 'close']);
});

test('filter page connects header and focused Android Back to the same discard action', () => {
  let hardwareBack;
  const FilterPage = load('shared/components/FilterPage', {
    ...definitions, useFocusedBack: { useFocusedBack: (action) => { hardwareBack = action; } },
  });
  let closed = 0;
  const tree = FilterPage({ title: 'Filters', onBack: () => closed++, children: null, footer: null });
  const screen = find(tree, 'Screen')[0];
  assert.equal(screen.header.type, 'ScreenHeader');
  screen.header.props.onBack();
  hardwareBack();
  assert.equal(closed, 2);
});

test('accounts filters open as a page; picker cancellation preserves the draft until Apply', () => {
  let index = 0;
  const slots = [];
  const scopes = [];
  const data = [{ provider: 'Bank', kind: 'Credit', name: 'Card', accountNumber: '1234' }];
  const Accounts = load('features/accounts/presentation/AccountsPortfolioView', {
    ...definitions,
    react: { useCallback: (fn) => fn, useEffect: () => {}, useState: (initial) => {
      const i = index++;
      if (!(i in slots)) slots[i] = initial;
      return [slots[i], (next) => { slots[i] = typeof next === 'function' ? next(slots[i]) : next; }];
    } },
    useLoadBoundary: { useLoadBoundary: (key) => key === 'accounts-portfolio' ? { data } : {} },
    creditUtilization: { isEligibleCreditAccount: () => false },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
    accountPortfolio: { filteredPortfolio: (_, provider, kind) => { scopes.push([provider, kind]); return []; },
      portfolioKindLabel: (kind) => kind, portfolioProviderLabel: (provider) => provider },
  });
  const render = () => { index = 0; return Accounts({ client: {} }); };
  const open = () => find(render(), 'ActionButton').find(({ label }) => label === 'Filters').onPress();
  const field = (label) => find(render(), 'SelectField').find((item) => item.label === label);

  open();
  assert.equal(find(render(), 'FilterPage').length, 1);
  assert.equal(find(render(), 'BottomSheet').length, 0);
  field('Provider').onPress();
  let sheet = find(render(), 'FilterChoiceSheet')[0];
  sheet.onChange('Bank');
  sheet.onClose();
  field('Account type').onPress();
  sheet = find(render(), 'FilterChoiceSheet')[0];
  sheet.onClose();
  assert.equal(field('Provider').value, 'Bank');
  assert.equal(field('Account type').value, 'All account types');
  assert.deepEqual(scopes.at(-1), [null, null]);
  find(render(), 'FilterPage')[0].onBack();
  open();
  assert.equal(field('Provider').value, 'All providers');
  field('Provider').onPress();
  sheet = find(render(), 'FilterChoiceSheet')[0];
  sheet.onChange('Bank');
  sheet.onClose();
  find(render(), 'SheetConfirmationAction')[0].onConfirm();
  assert.equal(find(render(), 'FilterPage').length, 0);
  assert.deepEqual(scopes.at(-1), ['Bank', null]);
});
