import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import { salaryIncreaseDelta } from '../src/features/salary/viewmodels/salaryHistorySeries.ts';
import { salaryOverviewMetrics } from '../src/features/salary/viewmodels/salaryHistoryOverview.ts';
import { formatCurrency, formatSalaryMonth } from '../src/features/salary/viewmodels/salaryPayslipList.ts';

const presentationSource = readFileSync(new URL('../src/features/salary/viewmodels/salaryIncreasePresentation.ts', import.meta.url), 'utf8');
const presentationJs = ts.transpileModule(presentationSource, { compilerOptions: { module: ts.ModuleKind.CommonJS } }).outputText;
const model = {};
const dependencies = { './salaryHistorySeries': { salaryIncreaseDelta }, './salaryHistoryOverview': { salaryOverviewMetrics },
  './salaryPayslipList': { formatCurrency } };
new Function('require', 'exports', presentationJs)((name) => dependencies[name], model);
const { salaryIncreasePresentation } = model;

const earlier = { month: '2026-01-01', ctc: 1100, gross: 1000, nett: 800, deductions: 200 };
const later = { month: '2026-04-01', ctc: 1250, gross: 1150, nett: 900, deductions: 250 };

test('all metrics prioritize take-home pay and higher deductions use the adverse tone', () => {
  const { metrics, headline } = salaryIncreasePresentation(earlier, later, 'all');
  assert.equal(headline.id, 'nett');
  assert.equal(headline.amount, '+' + formatCurrency(100));
  assert.equal(headline.tone, 'success');
  assert.deepEqual(metrics.map(({ id }) => id), ['ctc', 'gross', 'nett', 'deductions']);
  assert.equal(metrics.at(-1).tone, 'error');
  assert.equal(salaryIncreasePresentation(later, earlier, 'deductions').headline.tone, 'success');
});

test('one selected metric stays selected, decreases stay signed, and a zero baseline cannot produce a percentage', () => {
  const { metrics, headline } = salaryIncreasePresentation(later, earlier, 'gross');
  assert.equal(metrics.length, 1);
  assert.equal(headline.amount, '−' + formatCurrency(150));
  assert.equal(headline.trend, 'decrease');
  assert.equal(salaryIncreasePresentation({ ...earlier, nett: 0 }, later, 'nett').headline.percentage, undefined);
  assert.equal(salaryIncreasePresentation(later, later, 'nett').headline.trend, 'unchanged');
});

const jsx = (type, props) => typeof type === 'function' ? type(props) : { type, props };
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node || typeof node !== 'object' ? []
    : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];

function renderHarness(mode) {
  const source = readFileSync(new URL('../src/features/salary/presentation/components/SalaryIncreaseComparison.tsx', import.meta.url), 'utf8');
  const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  let index = 0;
  const slots = [];
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (x) => x, hairlineWidth: 1 } },
    react: { useState: (initial) => { const i = index++; if (!(i in slots)) slots[i] = initial; return [slots[i], (x) => { slots[i] = x; }]; } },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors(mode) }) },
    SessionActivity: { useSessionInteraction: () => () => {} },
    layoutTokens: { radius: {}, spacing: {}, typography: {} },
    SalaryHistoryPlot: { SalaryGroupedPlot: 'SalaryGroupedPlot' },
    salaryIncreasePresentation: { salaryIncreasePresentation },
    salaryPayslipList: { formatCurrency, formatSalaryMonth },
  };
  const output = {};
  new Function('require', 'exports', js)((name) => {
    const key = name.split('/').at(-1);
    return modules[name] ?? modules[key] ?? { [key]: key };
  }, output);
  return (metric = 'all') => { index = 0; return output.SalaryIncreaseComparison({ earlier, later, metric }); };
}

for (const mode of ['light', 'dark']) {
  test(`${mode} shows real bar pairs, collapsed metric rows, and accessible individual disclosures`, () => {
    const render = renderHarness(mode);
    const disclosure = (tree, label) => find(tree, 'Pressable').find((control) => control.accessibilityLabel.startsWith(label));
    let tree = render();
    assert.equal(find(tree, 'Text')[0].children, 'Increase in take-home pay');
    assert.deepEqual(find(tree, 'SalaryGroupedPlot')[0].points.map(({ values }) => values), [
      [1100, 1250], [1000, 1150], [800, 900], [200, 250],
    ]);
    assert.equal(disclosure(tree, 'Change by metric').accessibilityState.expanded, false);
    assert.equal(disclosure(tree, 'Deductions'), undefined);
    disclosure(tree, 'Change by metric').onPress();
    tree = render();
    assert.equal(disclosure(tree, 'Deductions').accessibilityState.expanded, false);
    assert.ok(find(tree, 'Text').some(({ style }) => style?.some((part) => part?.color === getAppColors(mode).feedback.error.foreground)));
    disclosure(tree, 'Take-home pay').onPress();
    tree = render();
    assert.equal(disclosure(tree, 'Take-home pay').accessibilityState.expanded, true);
    assert.ok(find(tree, 'Text').some(({ children }) => children === formatCurrency(800)));
    disclosure(tree, 'Deductions').onPress();
    tree = render();
    assert.equal(disclosure(tree, 'Take-home pay').accessibilityState.expanded, false);
    assert.equal(disclosure(tree, 'Deductions').accessibilityState.expanded, true);
    assert.equal(find(render('gross'), 'SalaryGroupedPlot')[0].points.length, 1);
    assert.ok(!JSON.stringify(tree).includes('ZAR'));
  });
}
