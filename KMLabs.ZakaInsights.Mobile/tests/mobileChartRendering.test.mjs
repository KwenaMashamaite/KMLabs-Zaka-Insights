import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { dirname, resolve } from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import React from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import ts from 'typescript';

const requirePackage = createRequire(import.meta.url);
const library = dirname(requirePackage.resolve('kmlabs.components.reactnative'));
const src = fileURLToPath(new URL('../src/', import.meta.url));
const native = {
  Text: ({ children, accessibilityLabel }) => React.createElement('span', { 'aria-label': accessibilityLabel }, children),
  View: ({ children, accessibilityLabel, accessibilityRole, accessibilityValue }) => React.createElement('div',
    { 'aria-label': accessibilityLabel, role: accessibilityRole, 'aria-valuetext': accessibilityValue?.text }, children),
  Pressable: ({ children, accessibilityLabel, accessibilityRole, accessibilityState }) => React.createElement('button',
    { 'aria-label': accessibilityLabel, role: accessibilityRole, 'aria-checked': accessibilityState?.checked }, children),
  ScrollView: ({ children }) => React.createElement('div', null, children),
  StyleSheet: { create: (styles) => styles, hairlineWidth: 1 },
  useWindowDimensions: () => ({ width: 320, fontScale: 2 }),
};
const svg = (name) => ({ children, height, width, fill, strokeDasharray }) => React.createElement(name,
  { width, height, fill, strokeDasharray: Array.isArray(strokeDasharray) ? strokeDasharray.join(' ') : strokeDasharray }, children);
const mocks = {
  AppThemeProvider: ({ theme }) => ({ useAppTheme: () => ({ colors: load(resolve(src, "theme/appTheme.ts")).getAppColors(theme), themeMode: theme }) }),
  BottomSheet: () => ({ BottomSheet: ({ children, title }) => React.createElement('section', { 'aria-label': title }, children) }),
  BudgetItemIcon: () => ({ BudgetItemIcon: ({ icon }) => React.createElement('i', { 'data-artwork': icon }) }),
  SessionActivity: () => ({ useSessionInteraction: () => () => {} }),
  AppArtwork: () => ({ AppArtwork: ({ name }) => React.createElement('i', { 'data-artwork': name }) }),
  Buttons: () => ({ ActionButton: ({ label }) => React.createElement('button', null, label) }),
  ActionButton: () => ({ ActionButton: ({ label }) => React.createElement('button', null, label) }),
  Panel: () => ({ Panel: native.View }),
  SegmentedTabs: () => ({ SegmentedTabs: ({ label }) => React.createElement('span', null, label) }),
  SelectField: () => ({ SelectField: ({ label, value }) => React.createElement('span', null, label + ': ' + value) }),
  FeedbackNotice: () => ({ FeedbackNotice: ({ title }) => React.createElement('span', null, title) }),
  BudgetChoiceSheet: () => ({ BudgetChoiceSheet: () => null }),
};
function load(path, theme = 'dark', cache = new Map()) {
  if (cache.has(path)) return cache.get(path);
  const { outputText } = ts.transpileModule(readFileSync(path, 'utf8'), { compilerOptions: {
    target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX,
  } });
  const contextualRequire = (name) => {
    if (name === 'react-native') return native;
    if (name === 'react-native-svg') return { __esModule: true, default: svg('svg'), Circle: svg('circle'), G: svg('g'), Line: svg('line'),
      Rect: svg('rect'), Text: svg('text'), Path: svg('path'), Polyline: svg('polyline') };
    if (name === 'kmlabs.components.reactnative') {
      const files = ['CartesianChart', 'ChartLegend', 'ChartTrack', 'CompositionRing'];
      return Object.assign({ SelectionMark: () => null, Icon: () => null }, ...files.map((file) => load(resolve(library, 'shared/charts', file + '.js'), theme, cache)));
    }
    if (!name.startsWith('.')) return requirePackage(name);
    const lastPart = name.split('/').at(-1);
    if (mocks[lastPart]) return mocks[lastPart]({ theme });
    const base = resolve(dirname(path), name);
    const candidate = [base + '.ts', base + '.tsx', base + '.js', base].find(existsSync);
    if (!candidate) throw Error('Unable to resolve ' + base);
    return load(candidate, theme, cache);
  };
  const output = { exports: {} };
  new Function('require', 'module', 'exports', outputText)(contextualRequire, output, output.exports);
  cache.set(path, output.exports);
  return output.exports;
}
const show = (Component, props) => renderToStaticMarkup(React.createElement(Component, props));

for (const theme of ['light', 'dark']) {
  test(`${theme}: Budget daily and Movement views retain the filter, totals and accessible daily-value entry`, () => {
    const { BudgetDailySpendView } = load(resolve(src, 'features/budgets/presentation/components/BudgetDailySpendView.tsx'), theme);
    const props = { group: 'Entertainment', groups: ['Entertainment'], total: 450, count: 3,
      fromDate: '2026-06-25', toDate: '2026-07-24',
      points: [{ date: '2026-06-27', amount: 200, transactionCount: 2 }, { date: '2026-07-03', amount: 100, transactionCount: 1 },
        { date: '2026-07-24', amount: 150, transactionCount: 1 }],
      onModeChange() {}, onGroupChange() {} };
    for (const mode of ['bars', 'movement']) {
      const html = show(BudgetDailySpendView, { ...props, mode });
      assert.match(html, /Filter daily spend, Entertainment/);
      assert.match(html, /R450[,.]00/);
      assert.match(html, /3 transactions/);
      assert.match(html, /Daily values/);
      assert.match(html, /25 Jun/);
      assert.match(html, /24 Jul/);
      assert.match(html, mode === 'bars' ? /<rect/ : /<polyline/);
    }
    assert.match(show(BudgetDailySpendView, { ...props, points: [], mode: 'bars' }), /No matching transactions/);
  });

  test(`${theme}: signed amounts and unavailable readings are exposed without rewriting values`, () => {
    const { CartesianChart } = load(resolve(src, 'shared/charts/CartesianChart.tsx'), theme);
    const html = show(CartesianChart, { points: [
      { key: 'jan', label: 'Jan', detailLabel: 'January 2026', values: [-34, undefined] },
      { key: 'feb', label: 'Feb', detailLabel: 'February 2026', values: [0, 112] },
    ], series: [{ label: 'Net', color: 'green' }, { label: 'Plan', color: 'blue' }],
    formatValue: (value) => 'R' + value, unitLabel: 'Amount (ZAR)', initiallyShowValues: true });
    assert.match(html, /R-34/);
    assert.match(html, /R0/);
    assert.match(html, /R112/);
    assert.match(html, /Unavailable/);
    assert.match(html, /January 2026/);
    assert.match(html, /February 2026/);
    assert.match(html, /fill="none"/);
    assert.equal((html.match(/<rect/g) ?? []).length, 2);
  });

  test(`${theme}: savings progress shows the real value when the graphic is full`, () => {
    const { ChartProgress } = load(resolve(src, 'shared/charts/ChartTrack.tsx'), theme);
    const html = show(ChartProgress, { percent: 115.4, label: 'Savings progress', valueText: '115.4%' });
    assert.match(html, /role="progressbar"/);
    assert.match(html, /aria-valuetext="115.4%"/);
    assert.match(html, /Savings progress · 115.4%/);
  });
}

for (const theme of ['light', 'dark']) {
  test(`${theme}: Budget Breakdown renders all six charts and the exclusive radio choices`, () => {
    const { BudgetBreakdownView } = load(resolve(src, 'features/budgets/presentation/components/BudgetBreakdownView.tsx'), theme);
    const props = { budget: { amount: 1600, availableAmount: 100 }, items: [
      { id: 1, name: 'Rent', icon: 'rent', amount: 1200, spentAmount: 1250 },
      { id: 2, name: 'Groceries', icon: 'groceries', amount: 300, spentAmount: 0 },
    ], onModeChange() {}, onChartTypeChange() {}, onShowItems() {} };
    for (const mode of ['actual', 'budgeted', 'expectations']) {
      for (const chartType of ['bar', 'pie']) {
        const html = show(BudgetBreakdownView, { ...props, mode, chartType });
        assert.equal((html.match(/role="radio"/g) ?? []).length, 5);
        assert.equal((html.match(/aria-checked="true"/g) ?? []).length, 2);
        assert.doesNotMatch(html, /role="checkbox"/);
        assert.match(html, /See what you spent by category/);
        assert.match(html, /Rent/);
        assert.equal(/<circle/.test(html), chartType === 'pie');
        if (mode === 'actual') assert.match(html, /Total spent/);
        if (mode === 'budgeted') assert.match(html, /Total budgeted/);
        if (mode === 'expectations') {
          assert.match(html, /Groceries/);
          assert.match(html, /Target/);
          if (chartType === 'bar') assert.match(html, /R50[,.]00 over/);
          else assert.match(html, /aria-label="Actual, R/);
        }
        if (chartType === 'pie' && mode !== 'expectations') assert.match(html, /Share/);
      }
    }
    assert.match(show(BudgetBreakdownView, { ...props, items: [], mode: 'actual', chartType: 'pie' }), /No spending to show/);
  });
}
