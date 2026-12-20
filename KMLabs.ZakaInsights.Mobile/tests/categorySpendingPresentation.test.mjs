import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import { formatMoney } from '../src/features/transactions/viewmodels/transactionFormatting.ts';

const source = readFileSync(new URL('../src/features/transactions/presentation/components/CategorySpendingBreakdown.tsx', import.meta.url), 'utf8');
const output = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
}).outputText;
const jsx = (type, props) => ({ type, props });
function renderSection(themeMode, mode, items, onModeChange) {
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    'react-native': { View: 'View', Pressable: 'Pressable', Text: 'Text', StyleSheet: { create: (styles) => styles } },
    'react-native-svg': { default: 'Svg', Circle: 'Circle', Path: 'Path' },
    AppThemeProvider: { useAppTheme: () => ({ themeMode, colors: getAppColors(themeMode) }) },
    ChartTrack: { ChartTrack: 'ChartTrack' }, Panel: { Panel: 'Panel' },
    BankProviderIcon: { BankProviderIcon: 'BankProviderIcon' },
    bankProviderPresentation: { bankProviderPresentation: (provider) => ({ label: provider + ' Bank' }) },
    layoutTokens: { radius: {}, spacing: {}, typography: {} },
    transactionFormatting: { formatMoney },
  };
  const exports = {};
  new Function('require', 'exports', output)((path) => modules[path] ?? modules[path.split('/').at(-1)], exports);
  return exports.CategorySpendingBreakdown({
    mode, items, total: items.reduce((total, item) => total + item.amount, 0), onModeChange,
  });
}

function nodes(value) {
  if (Array.isArray(value)) return value.flatMap(nodes);
  return value?.props ? [value, ...nodes(value.props.children)] : [];
}

const items = [
  { key: 'shop-1', name: 'Corner shop', cardLabel: 'Card 1234', provider: 'Capitec', amount: 45, percentage: 0.75 },
  { key: 'shop-2', name: 'Corner shop', amount: 15, percentage: 0.25 },
];

for (const theme of ['light', 'dark']) {
  test(theme + ' category shares use the same labelled amounts in bars and donut', () => {
    const selections = [];
    const bars = nodes(renderSection(theme, 'bars', items, (value) => selections.push(value)));
    assert.deepEqual(bars.filter(({ type }) => type === 'ChartTrack').map(({ props }) => props.percent), [75, 25]);
    assert.equal(bars.find(({ props }) => props.accessibilityLabel === 'Bar chart').props.accessibilityState.checked, true);
    bars.find(({ props }) => props.accessibilityLabel === 'Donut chart').props.onPress();
    assert.deepEqual(selections, ['pie']);
    const pie = nodes(renderSection(theme, 'pie', items));
    assert.equal(pie.filter(({ type }) => type === 'Circle').length, 2);
    assert.equal(pie.filter(({ type }) => type === 'ChartTrack').length, 0);
    for (const tree of [bars, pie]) {
      const labels = tree.filter(({ type }) => type === 'Text').map(({ props }) => props.children);
      for (const label of [formatMoney(45), formatMoney(15), '75%', '25%', 'Capitec Bank · 1234']) assert.ok(labels.includes(label), label);
    }
    assert.equal(pie.find(({ type }) => type === 'BankProviderIcon').props.size, 20);
    assert.ok(pie.some(({ props }) => props.children === formatMoney(60)));
  });
}

test('income-only categories do not plot zero shares or offer an empty chart switch', () => {
  const tree = nodes(renderSection('light', 'pie', []));
  assert.ok(tree.some(({ props }) => props.children === 'No money went out in this category for the selected period.'));
  assert.ok(!tree.some(({ type }) => type === 'Circle' || type === 'Pressable'));
});

test('custom category management remains available on empty details and uses confirmed deletion', () => {
  const detail = readFileSync(new URL('../src/features/transactions/presentation/screens/CategoryBreakdownView.tsx', import.meta.url), 'utf8');
  assert.match(detail, /empty=\{false\}/);
  assert.match(detail, /month === 'all' \? 'All time'/);
  assert.match(detail, /customCategory \? 'Custom category' : 'Bank category'/);
  assert.match(detail, /customCategory \? <ActionButton label="Edit"/);
  assert.match(detail, /customCategory \? <ActionButton label="Delete category".*setManagement\('delete'\)/);
  assert.match(detail, /management === 'delete' && customCategory \? <ConfirmationSheet/);
  assert.match(detail, /if \(!customCategory \|\| management !== 'delete' \|\| deleteFlight.current\) return/);
  assert.match(detail, /navigation.setParams\(\{ category: saved.name, customCategory: saved \}\)/);
});
