import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import * as model from '../src/features/benefits/viewmodels/petrolTransactionPresentation.ts';
import * as statements from '../src/features/benefits/viewmodels/petrolCardStatements.ts';
import * as limit from '../src/features/benefits/viewmodels/petrolCompanyLimit.ts';
import { bankProviderPresentation } from '../src/shared/components/bankProviderPresentation.ts';
import { formatCurrency } from '../src/features/salary/viewmodels/salaryPayslipList.ts';

const jsx = (type, props) => ({ type, props });
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node?.props ? [] : [
    ...(node.type === type ? [node.props] : []), ...find(node.props.children, type), ...find(node.props.footer, type),
  ];

function harness(file, name, mode = 'dark') {
  const js = ts.transpileModule(readFileSync(new URL('../src/features/benefits/presentation/' + file + '.tsx', import.meta.url), 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const slots = [];
  let index = 0;
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    react: { useState: (initial) => {
      const i = index++;
      if (!(i in slots)) slots[i] = typeof initial === 'function' ? initial() : initial;
      return [slots[i], (next) => { slots[i] = typeof next === 'function' ? next(slots[i]) : next; }];
    } },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', useWindowDimensions: () => ({ width: 360, fontScale: 1 }),
      StyleSheet: { create: (styles) => styles, hairlineWidth: 1 } },
    'kmlabs.components.reactnative': { SelectionMark: 'SelectionMark' },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors(mode) }) },
    SessionActivity: { useSessionInteraction: () => () => {} },
    layoutTokens: { spacing: {}, typography: {}, radius: {} },
    petrolTransactionPresentation: model, petrolCardStatements: statements, petrolCompanyLimit: limit,
    bankProviderPresentation: { bankProviderPresentation }, salaryPayslipList: { formatCurrency },
  };
  const exports = {};
  new Function('require', 'exports', js)((path) => {
    const key = path.split('/').at(-1);
    return modules[path] ?? modules[key] ?? { [key]: key };
  }, exports);
  return (props) => { index = 0; return exports[name](props); };
}

const charge = { id: 1, transactionDate: '2026-10-30T00:00:00', description: 'Transaction charge', totalAmount: 12.42,
  litres: null, vatInclusiveAmount: 0, odometer: 0, distanceKilometres: 0 };

test('statement sort fields independently round-trip all eight previously supported orders', () => {
  for (const [field, descending, ascending] of [
    ['date', 'recent', 'oldest'], ['odometer', 'odometer', 'odometerLowest'], ['litres', 'litres', 'litresLowest'],
    ['amount', 'highest', 'lowest'],
  ]) {
    assert.deepEqual(model.petrolSortSelection(descending), { field, order: 'descending' });
    assert.deepEqual(model.petrolSortSelection(ascending), { field, order: 'ascending' });
    assert.equal(model.petrolSortFor(field, 'descending'), descending);
    assert.equal(model.petrolSortFor(field, 'ascending'), ascending);
  }
  assert.equal(model.petrolSortLabel('recent'), 'Date · newest first');
  assert.equal(model.petrolSortLabel('lowest'), 'Amount · lowest first');
});

test('sort uses radio selection and applies field and order only on Apply sort', () => {
  const render = harness('PetrolSortSheet', 'PetrolSortSheet');
  const applied = [];
  let closed = 0;
  const props = { sort: 'recent', onApply: (sort) => applied.push(sort), onClose: () => closed++ };
  let tree = render(props);
  assert.equal(find(tree, 'SelectionMark').length, 4);
  const buttons = find(tree, 'Pressable');
  assert.ok(buttons.every((button) => button.accessibilityRole === 'radio'));
  assert.deepEqual(buttons.map(({ accessibilityState }) => accessibilityState.checked), [true, false, false, false]);
  assert.deepEqual(find(tree, 'SegmentedTabs')[0].options.map(({ label }) => label), ['Newest first', 'Oldest first']);
  buttons[2].onPress();
  tree = render(props);
  assert.deepEqual(find(tree, 'SegmentedTabs')[0].options.map(({ label }) => label), ['Highest first', 'Lowest first']);
  find(tree, 'SegmentedTabs')[0].onChange('ascending');
  tree = render(props);
  assert.deepEqual(applied, []);
  find(tree, 'ActionButton').find(({ label }) => label === 'Apply sort').onPress();
  assert.deepEqual(applied, ['litresLowest']);
  find(tree, 'BottomSheet')[0].onClose();
  assert.equal(closed, 1);
});

for (const mode of ['light', 'dark']) {
  test(mode + ': provider appears in the summary, not the details header or the transaction row', () => {
    const summary = harness('PetrolStatementSummary', 'PetrolStatementSummary', mode);
    const card = { provider: 'StandardBank', companyLimit: 1500 };
    const statement = { companyName: 'Example employer', statementMonth: '2026-10-01', totalAmount: 2213.91,
      usage: { litresFuelled: 121.3, kilometresCovered: 2235 } };
    let edited = 0;
    const summaryTree = summary({ card, statement, onEditLimit: () => edited++ });
    assert.equal(find(summaryTree, 'BankProviderIcon')[0].provider, 'StandardBank');
    assert.ok(find(summaryTree, 'Text').some(({ children }) => children === 'October 2026'));
    assert.ok(find(summaryTree, 'Text').some(({ children }) => children === formatCurrency(2213.91 - 1500)));
    find(summaryTree, 'Pressable').find(({ accessibilityLabel }) => accessibilityLabel === 'Edit company limit').onPress();
    assert.equal(edited, 1);

    const row = harness('PetrolTransactionCard', 'PetrolTransactionCard', mode);
    let opened = 0;
    const rowTree = row({ item: charge, onPress: () => opened++ });
    assert.equal(find(rowTree, 'BankProviderIcon').length, 0);
    assert.equal(find(rowTree, 'AppArtwork')[0].name, 'bankFees');
    assert.equal(find(rowTree, 'ControlIcon')[0].name, 'chevron-right');
    assert.match(find(rowTree, 'Pressable')[0].accessibilityLabel, /Transaction charge, 30 Oct 2026/);
    find(rowTree, 'Pressable')[0].onPress();
    assert.equal(opened, 1);
    assert.equal(find(row({ item: charge }), 'ControlIcon').length, 0);

    const details = harness('PetrolTransactionCard', 'PetrolTransactionDetails', mode);
    const detailsTree = details({ item: charge });
    const sheet = find(detailsTree, 'BottomSheet')[0];
    assert.equal(sheet.title, 'Statement transaction');
    assert.equal(sheet.subtitle, undefined);
    assert.equal(sheet.eyebrow, undefined);
    assert.deepEqual(find(detailsTree, 'Text').map(({ children }) => children),
      ['VAT-inclusive amount', formatCurrency(0), 'Odometer', '0 km', 'Distance', '0 km']);
    assert.equal(find(details({}), 'FeedbackNotice')[0].title, 'This transaction is no longer available');
  });
}

test('fuel, interest, fees and unrecognised records have distinct existing artwork with a generic fallback', () => {
  assert.equal(model.petrolTransactionArtwork({ ...charge, litres: 12, description: 'Fuel charge' }), 'fuel');
  assert.equal(model.petrolTransactionArtwork({ ...charge, description: 'Funding interest' }), 'chart');
  assert.equal(model.petrolTransactionArtwork({ ...charge, description: 'Admin fee' }), 'bankFees');
  assert.equal(model.petrolTransactionArtwork({ ...charge, description: 'Other' }), 'transactions');
  assert.equal(model.petrolTransactionLabel({ ...charge, merchant: '  Fuel stop ' }), 'Fuel stop');
});
