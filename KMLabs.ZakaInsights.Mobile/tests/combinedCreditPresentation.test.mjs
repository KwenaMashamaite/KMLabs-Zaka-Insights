import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { chartScale, chartSlots, datePosition } from 'kmlabs.components.reactnative/chartScale';
import { getAppColors } from '../src/theme/appTheme.ts';
import * as periods from '../src/features/accounts/viewmodels/creditPeriods.ts';
import * as creditUtilization from '../src/features/accounts/viewmodels/creditUtilization.ts';

const jsx = (type, props) => ({ type, props });
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node || typeof node !== 'object' ? []
    : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type), ...find(node.props.footer, type)];
const copy = (node) => find(node, 'Text').map(({ children }) => [children].flat().join('')).join(' ');

function harness(name, mode = 'dark') {
  const source = readFileSync(new URL(`../src/features/accounts/presentation/${name}.tsx`, import.meta.url), 'utf8');
  const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const slots = [];
  let index = 0;
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', ScrollView: 'ScrollView', Svg: 'Svg',
      StyleSheet: { create: (style) => style, hairlineWidth: 1 }, useWindowDimensions: () => ({ fontScale: 1 }) },
    react: { useState: (initial) => {
      const id = index++;
      if (!(id in slots)) slots[id] = typeof initial === 'function' ? initial() : initial;
      return [slots[id], (value) => { slots[id] = typeof value === 'function' ? value(slots[id]) : value; }];
    } },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors(mode), themeMode: mode }) },
    layoutTokens: { spacing: {}, radius: {}, typography: {} },
    chartScale: { chartScale, chartSlots, datePosition },
    'react-native-svg': { default: 'Svg', Circle: 'Circle', Defs: 'Defs', LinearGradient: 'LinearGradient',
      Line: 'Line', Path: 'Path', Rect: 'Rect', Stop: 'Stop' },
    chartFormatting: { formatChartTick: (value, format) => format(value) },
    accountPortfolio: { portfolioProviderLabel: (value) => value },
    creditPeriods: periods,
    creditUtilization,
  };
  const output = {};
  new Function('require', 'exports', js)((path) => {
    const key = path.split('/').at(-1);
    return modules[path] ?? modules[key] ?? { [key]: key };
  }, output);
  return (props) => { index = 0; return output[name](props); };
}

const rows = [
  { date: '2026-01-01', utilizedAmount: 70, creditLimit: 100 },
  { date: '2026-03-01', utilizedAmount: 20, creditLimit: 100 },
];

for (const mode of ['light', 'dark']) {
  test(`${mode}: combined history shows latest, period peak, both charts and a newest-first table`, () => {
    const render = harness('CombinedCreditHistory', mode);
    const props = { value: { points: rows } };
    let tree = render(props);
    assert.match(copy(tree), /20%.*Period peak · 70%/);
    assert.deepEqual(find(tree, 'CombinedCreditPlot').map(({ kind, rows }) => [kind, rows.map(({ value }) => value)]),
      [['bar', [70, 20]], ['line', [70, 20]]]);
    assert.equal(find(tree, 'ScrollView').length, 0);
    find(tree, 'Pressable')[0].onPress();
    tree = render(props);
    assert.equal(find(tree, 'Pressable')[0].accessibilityState.expanded, true);
    const table = find(tree, 'ScrollView')[0];
    const dates = find(table.children, 'Text').map(({ children }) => children).filter((item) => /2026/.test(item));
    assert.deepEqual(dates, ['1 Mar 2026', '1 Jan 2026']);
  });
}

test('combined filters stage options, dismiss just the picker and keep a custom range grouped', () => {
  const render = harness('CombinedCreditFiltersView');
  const applied = [];
  const props = { applied: { provider: null, period: '6', range: { from: '2026-01-01', to: '2026-03-01' } },
    providers: ['Bank'], earliest: '2026-01-01', onBack() {}, onApply: (value) => applied.push(value) };
  const field = (label) => find(render(props), 'SelectField').find((item) => item.label === label);
  const picker = () => find(render(props), 'FilterChoiceSheet')[0];
  field('Provider').onPress();
  assert.equal(find(render(props), 'FilterPage').length, 1);
  assert.equal(find(render(props), 'FilterChoiceSheet').length, 1);
  picker().onClose();
  assert.equal(field('Provider').value, 'All providers');
  field('Provider').onPress();
  picker().onChange('Bank');
  picker().onClose();
  field('Period').onPress();
  picker().onChange('custom');
  picker().onClose();
  field('From').onPress();
  let tree = render(props);
  assert.equal(find(tree, 'FilterChoiceSheet').length, 0);
  const date = find(tree, 'CalendarDatePicker')[0];
  date.onSelect('2026-01-01');
  date.onClose();
  assert.equal(field('Provider').value, 'Bank');
  assert.equal(applied.length, 0);
  tree = render(props);
  find(tree, 'ActionButton').find(({ label }) => label === 'Apply filters').onPress();
  assert.equal(applied[0].period, 'custom');
  assert.equal(applied[0].range.from, '2026-01-01');
  assert.equal(applied[0].provider, 'Bank');
});

test('scope captions reflect the true preset months or custom days', () => {
  const range = { from: '2026-07-01', to: '2026-12-19' };
  assert.equal(periods.creditRangeLabel(range), 'Jul – Dec 2026');
  assert.equal(periods.creditRangeLabel(range, true), '1 Jul – 19 Dec 2026');
  assert.equal(periods.creditRangeLabel({ from: '2025-12-01', to: '2026-02-05' }), 'Dec 2025 – Feb 2026');
});

test('charts preserve unreported months as gaps and render no bar for missing values', () => {
  const render = harness('CombinedCreditPlot');
  const rows = [
    { date: '2026-01-01', value: 40 }, { date: '2026-03-01', value: 50 },
    { date: '2026-04-01' }, { date: '2026-05-01', value: 0 },
  ];
  const format = (value) => String(value);
  const props = { rows, color: 'blue', formatValue: format, formatTick: format };
  assert.equal(find(render({ ...props, kind: 'bar' }), 'Rect').length, 3);
  const line = render({ ...props, kind: 'line' });
  const items = line.props.children[1].props.children.props.children[0].props.children.find((child) => Array.isArray(child) && child[0]?.props?.points);
  assert.equal(items.length, 3);
  assert.ok(items.every(({ props }) => props.points.length === 1));
  assert.equal(find(render({ ...props, rows: [{ date: '2026-01-01' }], kind: 'line' }), 'Svg').length, 0);
});
