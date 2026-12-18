import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import * as usage from '../src/features/benefits/viewmodels/petrolUsage.ts';
import * as statementLabels from '../src/features/benefits/viewmodels/petrolCardStatements.ts';

const statements = [
  { id: 4, statementMonth: '2026-05-01', usage: { litresFuelled: 50, kilometresCovered: 460 } },
  { id: 3, statementMonth: '2026-04-01', usage: { litresFuelled: 40.5, kilometresCovered: 300 } },
  { id: 2, statementMonth: '2026-03-01', usage: { litresFuelled: 0, kilometresCovered: 440 } },
  { id: 1, statementMonth: '2026-01-01', usage: null },
];
const card = { provider: 'StandardBank', id: 8, statements };

test('comparison anchors to the opened statement, not the latest upload or another card', () => {
  const sameMonth = { ...statements[1], id: 9 };
  const rows = usage.petrolUsageComparison({ ...card, statements: [...statements, sameMonth] }, statements[1]);
  assert.deepEqual(rows.map(({ month }) => month), ['2026-03-01', '2026-04-01']);
  assert.deepEqual(rows.map(({ fuel }) => fuel), [0, 40.5]);
  assert.equal(usage.petrolUsageDifference(rows, 'fuel'), usage.petrolUsageValue('fuel', 40.5) + ' more in April 2026');
  assert.equal(usage.petrolUsageDifference(rows, 'distance'), '140 km less in April 2026');
});

test('comparison does not invent a reading, skip the previous statement, or compare a first statement to zero', () => {
  const rows = usage.petrolUsageComparison(card, statements[2]);
  assert.equal(rows[0].month, '2026-01-01');
  assert.equal(rows[0].fuel, undefined);
  assert.equal(usage.petrolUsageDifference(rows, 'fuel'), 'Both statements need a reading to compare.');
  assert.equal(usage.petrolUsageDifference(usage.petrolUsageComparison(card, statements[3]), 'fuel'), 'No earlier statement to compare.');
  assert.equal(usage.petrolUsageDifference([{ fuel: 0 }, { fuel: 0 }], 'fuel'), 'No change from the previous statement.');
});

test('all-time History keeps both measures, true zeros, missing readings, and distinct card statements', () => {
  const foreign = { ...card, provider: 'Other', statements: [statements[1]] };
  const history = usage.petrolUsageStatements([card, foreign]);
  assert.equal(history.length, 5);
  assert.equal(new Set(history.map(({ key }) => key)).size, 5);
  assert.deepEqual(history.map(({ fuel }) => fuel), [undefined, 0, 40.5, 40.5, 50]);
  assert.deepEqual(history.map(({ distance }) => distance), [undefined, 440, 300, 300, 460]);
  assert.equal(usage.petrolUsageRange(history), 'January – May 2026');
  assert.equal(usage.petrolUsageRange([{ month: '2025-12-01' }, { month: '2026-01-01' }]), 'December 2025 – January 2026');
});

const jsx = (type, props) => ({ type, props });
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node?.props ? [] : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];
const childrenText = (value) => Array.isArray(value) ? value.join('') : value;

function panelHarness(mode, width) {
  const file = new URL('../src/features/benefits/presentation/PetrolUsagePanel.tsx', import.meta.url);
  const js = ts.transpileModule(readFileSync(file, 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const positions = {};
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (styles) => styles, hairlineWidth: 1 },
      useWindowDimensions: () => ({ width, fontScale: 1 }) },
    'kmlabs.components.reactnative': { Icon: 'Icon' },
    useWorkspacePosition: { useWorkspacePosition: (key, initial) => {
      if (!(key in positions)) positions[key] = initial;
      return [positions[key], (next) => { positions[key] = typeof next === 'function' ? next(positions[key]) : next; }];
    } },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors(mode), themeMode: mode }) },
    SessionActivity: { useSessionInteraction: () => () => {} },
    layoutTokens: { spacing: {}, typography: {}, radius: {} },
    petrolUsage: usage,
    petrolCardStatements: statementLabels,
  };
  const exports = {};
  new Function('require', 'exports', js)((path) => {
    const key = path.split('/').at(-1);
    return modules[path] ?? modules[key] ?? { [key]: key };
  }, exports);
  return () => exports.PetrolUsagePanel({ card, cards: [card, { ...card, provider: 'Other', statements: [statements[1]] }], statement: statements[1] });
}

for (const [theme, width] of [['light', 320], ['dark', 400]]) {
  test(theme + ': measurements compare two statements; History displays both complete series and opens exact values', () => {
    const render = panelHarness(theme, width);
    let tree = render();
    const choose = (kind) => find(tree, 'SegmentedTabs')[0].onChange(kind);
    assert.deepEqual(find(tree, 'SegmentedTabs')[0].options.map(({ label }) => label), ['Fuel usage', 'Distance', 'History']);
    assert.deepEqual(find(tree, 'PetrolUsagePlot')[0].points.map(({ value }) => value), [0, 40.5]);
    choose('distance');
    tree = render();
    assert.deepEqual(find(tree, 'PetrolUsagePlot')[0].points.map(({ value }) => value), [440, 300]);
    choose('history');
    tree = render();
    assert.deepEqual(find(tree, 'PetrolUsagePlot').map(({ points }) => points.map(({ value }) => value)),
      [[undefined, 0, 40.5, 50], [undefined, 440, 300, 460]]);
    const disclosure = () => find(tree, 'Pressable')[0];
    assert.equal(disclosure().accessibilityState.expanded, false);
    disclosure().onPress();
    tree = render();
    assert.equal(disclosure().accessibilityState.expanded, true);
    const names = find(tree, 'Text').map(({ children }) => childrenText(children));
    assert.ok(names.indexOf('May 2026') < names.indexOf('January 2026'));
    assert.ok(names.includes((width === 320 ? 'Distance: ' : '') + 'Unavailable'));
    find(tree, 'SegmentedTabs')[1].onChange('all');
    tree = render();
    assert.equal(find(tree, 'PetrolUsagePlot')[0].points.length, 5);
    assert.equal(find(tree, 'Text').map(({ children }) => childrenText(children)).includes('5 statements'), true);
    choose('fuel');
    assert.equal(find(render(), 'PetrolUsagePlot')[0].points.length, 2);
  });
}
