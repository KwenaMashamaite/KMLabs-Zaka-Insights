import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import * as overview from '../src/features/salary/viewmodels/salaryHistoryOverview.ts';
import * as series from '../src/features/salary/viewmodels/salaryHistorySeries.ts';
import { formatCurrency } from '../src/features/salary/viewmodels/salaryPayslipList.ts';
import { getAppColors } from '../src/theme/appTheme.ts';

const month = (value, nett) => ({ month: value + '-01T00:00:00Z', nett, gross: nett + 50, ctc: nett + 100, deductions: 50 });
const dec = month('2026-12', 100.01);
const jan = month('2027-01', 0);
const feb = month('2027-02', 100);
const observed = [dec, feb];
const points = [dec, jan, feb];
const defaultFilters = series.initialSalaryHistoryFilters();

const jsx = (type, props) => typeof type === 'function' ? type(props) : { type, props };
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node || typeof node !== 'object' ? []
    : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type), ...find(node.props.footer, type)];

function harness(file, mode, modules = {}) {
  const source = readFileSync(new URL('../src/features/salary/presentation/components/' + file + '.tsx', import.meta.url), 'utf8');
  const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  let index = 0;
  const slots = [];
  const definitions = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', ScrollView: 'ScrollView',
      useWindowDimensions: () => ({ fontScale: 1 }), StyleSheet: { create: (style) => style, hairlineWidth: 1 } },
    react: { useState: (initial) => { const slot = index++; if (!(slot in slots)) slots[slot] = initial; return [slots[slot], (value) => { slots[slot] = typeof value === 'function' ? value(slots[slot]) : value; }]; } },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors(mode) }) },
    layoutTokens: { spacing: {}, radius: {}, typography: {} },
    salaryHistoryOverview: overview, salaryHistorySeries: series, salaryPayslipList: { formatCurrency },
    ...modules,
  };
  const output = {};
  new Function('require', 'exports', js)((name) => {
    const key = name.split('/').at(-1);
    return definitions[name] ?? definitions[key] ?? { [key]: key };
  }, output);
  return (props) => { index = 0; return output[file](props); };
}

test('actual months preserve real zeros, leave missing months blank and group by year', () => {
  const months = overview.salaryOverviewMonths(points, observed);
  assert.equal(months[1].actual, undefined);
  assert.equal(overview.salaryOverviewMonths(points, [jan])[1].actual.nett, 0);
  assert.deepEqual(overview.groupSalaryOverviewYears(months).map(({ year, months }) => [year, months.length]), [['2026', 1], ['2027', 2]]);
  assert.match(overview.salaryOverviewRange(points), /2026.*2027/);
  assert.equal(overview.latestSalaryChange(observed).previous, dec);
  assert.equal(overview.latestSalaryChange(observed).delta, -0.01);
  assert.equal(overview.latestSalaryChange([dec]).delta, undefined);
  assert.deepEqual(overview.salaryOverviewMetrics('nett').map(({ id }) => id), ['nett']);
});

for (const mode of ['light', 'dark']) {
  test(`${mode} chart keeps the existing heading without a currency label or information control`, () => {
    const render = harness('SalaryHistoryChart', mode);
    const props = { metric: 'all', points, observed };
    let tree = render(props);
    assert.equal(find(tree, 'Text')[0].children, 'Salary over time');
    assert.equal(find(tree, 'ChartLegend')[0].entries.length, 4);
    assert.equal(find(tree, 'SalaryHistoryPlot')[0].months[1].actual, undefined);
    assert.ok(!JSON.stringify(tree).includes('ZAR'));
    assert.equal(find(tree, 'ControlIcon').length, 0);
    assert.equal(find(tree, 'SalaryMonthlyValues')[0].expanded, false);
    find(tree, 'SalaryMonthlyValues')[0].onToggle();
    tree = render({ ...props, metric: 'nett' });
    assert.equal(find(tree, 'SalaryMonthlyValues')[0].expanded, true);
    assert.deepEqual(find(tree, 'ChartLegend')[0].entries.map(({ id }) => id), ['nett']);
  });
}

test('monthly disclosure highlights the latest actual period and reports gaps without zero values', () => {
  const render = harness('SalaryMonthlyValues', 'dark');
  const props = { months: overview.salaryOverviewMonths(points, observed), latestMonth: feb.month,
    series: [{ id: 'nett', label: 'Take-home pay', color: 'accent' }], onToggle() {} };
  assert.equal(find(render({ ...props, expanded: false }), 'ScrollView').length, 0);
  const tree = render({ ...props, expanded: true });
  assert.equal(find(tree, 'ScrollView').length, 2);
  const amounts = find(tree, 'Text').filter(({ accessibilityLabel }) => accessibilityLabel);
  assert.equal(amounts[1].children, '—');
  assert.match(amounts[1].accessibilityLabel, /No payslip value/);
  assert.equal(amounts[2].children, formatCurrency(100));
});

test('filter changes are staged, custom date selection returns to the draft, and Apply commits once', () => {
  const render = harness('SalaryHistoryFiltersView', 'dark');
  const applied = [];
  let closed = 0;
  const props = { filters: defaultFilters, providers: ['All', 'Payroll Co'], start: '2026-01-01', end: '2027-02-28',
    onApply: (value) => applied.push(value), onClose: () => closed++ };
  const button = (tree, label) => find(tree, 'ActionButton').find((p) => p.label === label);
  const field = (tree, label) => find(tree, 'SelectField').find((p) => p.label === label);
  const pick = (tree, label) => {
    const picker = find(tree, 'FilterChoiceSheet')[0];
    picker.onChange(picker.options.find((option) => option.label === label).value);
    picker.onClose();
  };
  const sheet = () => render(props);
  assert.equal(button(sheet(), 'Apply filters').disabled, true);
  assert.equal(find(sheet(), 'FilterPage').length, 1);
  assert.equal(find(sheet(), 'FilterChoiceSheet').length, 0);
  field(sheet(), 'Provider').onPress();
  assert.equal(find(sheet(), 'FilterChoiceSheet').length, 1);
  assert.equal(find(sheet(), 'SelectablePanel').length, 0);
  find(sheet(), 'FilterChoiceSheet')[0].onClose();
  assert.equal(field(sheet(), 'Provider').value, 'All providers');
  field(sheet(), 'Provider').onPress();
  pick(sheet(), 'Payroll Co');
  assert.equal(applied.length, 0);
  field(sheet(), 'Period').onPress();
  pick(sheet(), 'Custom date range');
  field(sheet(), 'From').onPress();
  const calendar = find(sheet(), 'CalendarDatePicker')[0];
  assert.equal(find(sheet(), 'FilterChoiceSheet').length, 0);
  calendar.onSelect('2026-12-01');
  calendar.onClose();
  assert.equal(find(sheet(), 'CalendarDatePicker').length, 0);
  assert.ok(field(sheet(), 'To'));
  button(sheet(), 'Apply filters').onPress();
  assert.equal(closed, 1);
  assert.equal(applied.length, 1);
  assert.deepEqual(applied[0], { ...defaultFilters, provider: 'Payroll Co', period: 'custom', from: '2026-12-01' });
});

test('increase uses the same draft filter with Reset on the page and only Apply in its footer', () => {
  const render = harness('SalaryHistoryFiltersView', 'dark');
  let applied = 0;
  const props = { mode: 'increase', filters: { ...defaultFilters, provider: 'Payroll Co' },
    providers: ['All', 'Payroll Co'], start: '2026-01-01', end: '2027-02-28',
    onApply: () => applied++, onClose: () => {} };
  const sheet = find(render(props), 'FilterPage')[0];
  assert.equal(sheet.title, 'Salary increase filters');
  assert.deepEqual(find(sheet.footer, 'ActionButton').filter(Boolean).map(({ label }) => label), ['Apply filters']);
  const reset = find(sheet.children, 'ActionButton').find(({ label }) => label === 'Reset');
  reset.onPress();
  assert.equal(applied, 0);
  const next = find(render(props), 'FilterPage')[0];
  assert.equal(find(next.children, 'SelectField').find(({ label }) => label === 'Provider').value, 'All providers');
  assert.equal(find(next.footer, 'ActionButton')[0].disabled, false);
});
