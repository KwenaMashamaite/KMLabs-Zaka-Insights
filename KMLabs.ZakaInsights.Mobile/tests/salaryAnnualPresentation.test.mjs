import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import * as model from '../src/features/salary/viewmodels/salaryAnnualPresentation.ts';
import { formatCurrency } from '../src/features/salary/viewmodels/salaryPayslipList.ts';

const rows = [
  { year: '2024', months: 12, ctc: 1000, bonus: 100, gross: 900, deductions: 200, nett: 700 },
  { year: '2026', months: 4, ctc: 500, bonus: 0, gross: 400, deductions: 100, nett: 300 },
];

test('annual presentation shows the latest observed year and actual totals, including zero bonus', () => {
  const all = model.presentAnnualSalary(rows, 'all');
  assert.equal(all.period, '2024 – 2026');
  assert.equal(all.latest, rows[1]);
  assert.equal(all.headline, 'take-home pay');
  assert.equal(all.amount, 300);
  assert.deepEqual(all.metrics.map(({ id }) => id), ['ctc', 'bonus', 'gross', 'deductions', 'nett']);
  const bonus = model.presentAnnualSalary(rows, 'bonus');
  assert.equal(bonus.amount, 0);
  assert.deepEqual(bonus.metrics.map(({ id }) => id), ['bonus']);
  assert.equal(model.presentAnnualSalary([rows[1]], 'all').period, '2026');
  assert.equal(model.presentAnnualSalary([], 'all').amount, undefined);
});

const jsx = (type, props) => ({ type, props });
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node || typeof node !== 'object' ? [] : [
    ...(node.type === type ? [node.props] : []), ...find(node.props.children, type), ...find(node.props.footer, type),
  ];

function harness(name, mode) {
  const file = new URL(`../src/features/salary/presentation/components/${name}.tsx`, import.meta.url);
  const js = ts.transpileModule(readFileSync(file, 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const slots = [];
  let index = 0;
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    react: { useState: (initial) => {
      const i = index++;
      if (!(i in slots)) slots[i] = initial;
      return [slots[i], (next) => { slots[i] = typeof next === 'function' ? next(slots[i]) : next; }];
    } },
    'react-native': { View: 'View', ScrollView: 'ScrollView', Text: 'Text', Pressable: 'Pressable',
      StyleSheet: { create: (styles) => styles, hairlineWidth: 1 }, useWindowDimensions: () => ({ fontScale: 1 }) },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors(mode), themeMode: mode }) },
    SessionActivity: { useSessionInteraction: () => () => {} },
    layoutTokens: { spacing: {}, typography: {}, radius: {} },
    salaryAnnualPresentation: model,
    salaryPayslipList: { formatCurrency },
    SalaryHistoryPlot: { SalaryGroupedPlot: 'SalaryGroupedPlot' },
  };
  const exports = {};
  new Function('require', 'exports', js)((path) => {
    const key = path.split('/').at(-1);
    return modules[path] ?? modules[key] ?? { [key]: key };
  }, exports);
  return (props) => { index = 0; return exports[name](props); };
}

for (const mode of ['light', 'dark']) {
  test(`${mode}: grouped years show coverage and disclosure reveals exact accessible values`, () => {
    const render = harness('SalaryAnnualComparison', mode);
    const props = { rows, metrics: model.annualMetrics };
    let tree = render(props);
    assert.deepEqual(find(tree, 'SalaryGroupedPlot')[0].points.map(({ key, caption, values }) => [key, caption, values[1]]),
      [['2024', '12 months', 100], ['2026', '4 months', 0]]);
    const disclosure = () => find(tree, 'Pressable').find(({ accessibilityLabel }) => accessibilityLabel === 'Annual values');
    assert.equal(disclosure().accessibilityState.expanded, false);
    assert.equal(find(tree, 'ScrollView').length, 0);
    disclosure().onPress();
    tree = render(props);
    assert.equal(disclosure().accessibilityState.expanded, true);
    assert.ok(find(tree, 'Text').some(({ accessibilityLabel }) => accessibilityLabel === `Bonus, 2026, ${formatCurrency(0)}`));
    assert.ok(!JSON.stringify(tree).includes('ZAR'));
    find(tree, 'View').find(({ onLayout }) => onLayout).onLayout({ nativeEvent: { layout: { width: 320 } } });
    assert.equal(find(render(props), 'ScrollView')[0].scrollEnabled, false);
    find(tree, 'View').find(({ onLayout }) => onLayout).onLayout({ nativeEvent: { layout: { width: 220 } } });
    assert.equal(find(render(props), 'ScrollView')[0].scrollEnabled, true);
  });
}

test('annual filter page stages Provider/Metric, resets without applying, and commits only on Apply', () => {
  const render = harness('SalaryAnnualFiltersView', 'dark');
  const applied = [];
  let closed = 0;
  const filters = { provider: 'Sage', metric: 'gross' };
  const props = { filters, providers: ['All', 'Sage'], onApply: (value) => applied.push(value), onClose: () => closed++ };
  let tree = render(props);
  const action = (label) => find(tree, 'ActionButton').find((x) => x.label === label);
  assert.deepEqual(find(tree, 'SelectField').map(({ label }) => label), ['Provider', 'Metric']);
  assert.equal(action('Apply filters').disabled, true);
  assert.equal(action('Cancel'), undefined);
  find(tree, 'SelectField').find(({ label }) => label === 'Metric').onPress();
  tree = render(props);
  assert.equal(find(tree, 'FilterPage').length, 1);
  assert.equal(find(tree, 'BottomSheet').length, 0);
  assert.equal(find(tree, 'FilterChoiceSheet').length, 1);
  const picker = find(tree, 'FilterChoiceSheet')[0];
  picker.onChange(picker.options.find(({ label }) => label === 'Bonus').value);
  picker.onClose();
  tree = render(props);
  assert.deepEqual(applied, []);
  assert.equal(action('Apply filters').disabled, false);
  action('Reset').onPress();
  tree = render(props);
  assert.deepEqual(applied, []);
  action('Apply filters').onPress();
  assert.deepEqual(applied, [{ provider: 'All', metric: 'all' }]);
  assert.equal(closed, 1);
});
