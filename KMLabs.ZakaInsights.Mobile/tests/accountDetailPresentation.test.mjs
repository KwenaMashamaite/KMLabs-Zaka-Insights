import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import * as portfolio from '../src/features/accounts/viewmodels/accountPortfolio.ts';
import * as periods from '../src/features/accounts/viewmodels/creditPeriods.ts';
import * as utilization from '../src/features/accounts/viewmodels/creditUtilization.ts';
import { groupAccountStatements } from '../src/features/accounts/viewmodels/accountStatementHistory.ts';

const jsx = (type, props) => ({ type, props });
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node || typeof node !== 'object' ? []
    : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];
const copy = (node) => find(node, 'Text').map(({ children }) => [children].flat().join('')).join(' ');

function harness(file, exported, mode = 'dark') {
  const src = readFileSync(new URL(`../src/features/accounts/presentation/${file}.tsx`, import.meta.url), 'utf8');
  const js = ts.transpileModule(src, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  let index = 0;
  const slots = [];
  const definitions = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (styles) => styles, hairlineWidth: 1 } },
    'react-native-svg': { default: 'Svg', Path: 'Path' },
    react: { useState: (initial) => {
      const key = index++;
      if (!(key in slots)) slots[key] = typeof initial === 'function' ? initial() : initial;
      return [slots[key], (next) => { slots[key] = typeof next === 'function' ? next(slots[key]) : next; }];
    } },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors(mode), themeMode: mode }) },
    layoutTokens: { spacing: {}, typography: {}, radius: {} },
    accountPortfolio: portfolio, creditPeriods: periods, creditUtilization: utilization,
  };
  const output = {};
  new Function('require', 'exports', js)((path) => {
    const key = path.split('/').at(-1);
    return definitions[path] ?? definitions[key] ?? { [key]: key };
  }, output);
  return (props) => { index = 0; return output[exported](props); };
}

const account = { name: 'Named card', provider: 'discovery', accountNumber: '0009876', kind: 'Credit',
  creditLimit: 1000, availableBalance: 667, currentBalance: -333 };

for (const mode of ['light', 'dark']) {
  test(`${mode}: details show current balance only, preserve the name and edit affordance`, () => {
    const render = harness('AccountDetailCard', 'AccountDetailCard', mode);
    let edited = 0;
    const props = { account, disabled: false, onEdit: () => edited++ };
    const tree = render(props);
    assert.equal(find(tree, 'AccountBrandRow')[0].name, account.name);
    assert.match(copy(tree), /Current balance/);
    assert.doesNotMatch(copy(tree), /Available balance|667/);
    assert.ok(find(tree, 'Text').some(({ style }) => style.some((item) => item?.color === getAppColors(mode).error)));
    find(tree, 'AccountBrandRow')[0].action.props.onPress();
    assert.equal(edited, 1);
    assert.match(copy(render({ ...props, account: { ...account, currentBalance: null } })), /Unavailable/);
  });
}

test('statement years and months sort newest first without changing PDF availability', () => {
  const result = groupAccountStatements([{ month: '2025-01', documentId: 5 }, { month: '2026-05' }, { month: '2025-12' }]);
  assert.deepEqual(result, [{ year: '2026', rows: [{ month: '2026-05' }] },
    { year: '2025', rows: [{ month: '2025-12' }, { month: '2025-01', documentId: 5 }] }]);
});

test('individual credit pages keep the latest summary while browsing older history and retain saved targets', () => {
  const render = harness('CreditUtilizationView', 'CreditUtilizationPanel');
  const row = (date, utilizedAmount, targetAmount) => ({ date, utilizedAmount, creditLimit: 100, targetAmount });
  const value = { targetPercent: 50, points: [
    row('2025-01-01', 20, 55), row('2026-03-01', 30, 50), row('2026-05-01', 70, 50),
  ] };
  let editing = 0;
  const props = { value, account, onEditTarget: () => editing++ };
  let tree = render(props);
  const button = (label) => find(tree, 'Pressable').find(({ accessibilityLabel }) => accessibilityLabel === label);
  assert.equal(button('Newer months').disabled, true);
  assert.deepEqual(find(tree, 'CombinedCreditPlot')[0].rows.map(({ value, target }) => [value, target]), [[30, 50], [70, 50]]);
  assert.match(copy(tree), /Latest utilisation.*70%.*Target · 50%/);
  find(tree, 'ActionButton')[0].onPress();
  assert.equal(editing, 1);
  button('Older months').onPress();
  tree = render(props);
  assert.equal(button('Older months').disabled, true);
  assert.match(copy(tree), /Latest utilisation.*70%/);
  find(tree, 'Pressable').find(({ accessibilityState }) => accessibilityState?.expanded === false).onPress();
  tree = render(props);
  assert.match(copy(tree), /Date Utilisation 1 Jan 2025 20%/);
  assert.ok(find(tree, 'Text').some(({ accessibilityLabel }) => accessibilityLabel === '20%, target 55%'));
});
