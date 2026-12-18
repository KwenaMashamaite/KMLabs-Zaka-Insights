import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import * as salaryPayslipList from '../src/features/salary/viewmodels/salaryPayslipList.ts';

const source = new URL('../src/features/salary/presentation/components/SalaryPayslipYearList.tsx', import.meta.url);
const js = ts.transpileModule(readFileSync(source, 'utf8'), {
  compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
}).outputText;
const jsx = (type, props) => ({ type, props });
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node || typeof node !== 'object' ? [] : [
    ...(node.type === type ? [node.props] : []), ...find(node.props.children, type),
  ];

function harness(mode) {
  let index;
  const slots = [];
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    react: { useState: (initial) => {
      const i = index++;
      if (!(i in slots)) slots[i] = initial;
      return [slots[i], (update) => { slots[i] = update(slots[i]); }];
    } },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable',
      StyleSheet: { create: (styles) => styles, hairlineWidth: 1 } },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors(mode) }) },
    SessionActivity: { useSessionInteraction: () => () => {} },
    layoutTokens: { radius: {}, spacing: {}, typography: {} },
    salaryPayslipList,
  };
  const exports = {};
  new Function('require', 'exports', js)((name) => {
    const key = name.split('/').at(-1);
    return modules[name] ?? modules[key] ?? { [key]: key };
  }, exports);
  return (props) => { index = 0; return exports.SalaryPayslipYearList(props); };
}

const latest = { id: 1, provider: 'Test Payroll', salaryMonth: '2026-09-01', nettPay: 65432.10 };
const older = { id: 2, provider: 'Other Payroll', salaryMonth: '2025-02-01', nettPay: 98765.40 };
const third = { ...older, id: 3, salaryMonth: '2024-02-01' };

for (const mode of ['light', 'dark']) {
  test(`${mode}: independent year groups render standalone month cards without amounts and open the original record`, () => {
    const render = harness(mode);
    const opened = [];
    const props = { paySlips: [latest, older, third], filtered: false, onOpen: (value) => opened.push(value) };
    let tree = render(props);
    const controls = () => find(tree, 'Pressable');
    assert.deepEqual(controls().map(({ accessibilityLabel }) => accessibilityLabel),
      ['2026, 1 month', 'September 2026, Test Payroll', '2025, 1 month', '2024, 1 month']);
    assert.deepEqual(find(tree, 'Text').map(({ children }) => children),
      ['2026', '1 month', '09', 'September', 'Test Payroll', '2025', '1 month', '2024', '1 month']);
    assert.equal(find(tree, 'AppArtwork')[0].name, 'calendar');
    assert.equal(find(tree, 'Panel').length, 1);
    controls()[1].onPress();
    assert.deepEqual(opened, [latest]);
    controls()[2].onPress();
    tree = render(props);
    assert.equal(controls()[2].accessibilityState.expanded, true);
    assert.equal(find(tree, 'Panel').length, 2);
    assert.ok(controls().some(({ accessibilityLabel }) => accessibilityLabel === 'February 2025, Other Payroll'));
    assert.equal(controls().at(-1).accessibilityState.expanded, false);
    controls()[0].onPress();
    tree = render(props);
    assert.equal(controls()[0].accessibilityState.expanded, false);
    assert.equal(find(tree, 'Panel').length, 1);
  });
}

test('search or provider filtering initially reveals results in every matching year', () => {
  const tree = harness('dark')({ paySlips: [older, third], filtered: true, onOpen() {} });
  assert.equal(find(tree, 'Panel').length, 2);
  assert.deepEqual(find(tree, 'Pressable').filter(({ accessibilityState }) => accessibilityState)
    .map(({ accessibilityState }) => accessibilityState.expanded), [true, true]);
});
