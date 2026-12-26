import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';

const source = (path) => readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');
const workspace = source('features/reports/presentation/BudgetReportSnapshotView.tsx');
const history = source('features/reports/presentation/BudgetReportHistoryView.tsx');
const more = source('features/more/presentation/MoreNavigator.tsx');

test('Budget reports has one route, one heading, and three primary tabs', () => {
  assert.match(workspace, /value: 'snapshot', label: 'Snapshot'.*value: 'analysis', label: 'Analysis'.*value: 'history', label: 'History'/s);
  assert.doesNotMatch(workspace, /<ActionButton label="History"/);
  assert.doesNotMatch(more, /<Stack.Screen name="BudgetReportHistory"|navigate\('BudgetReportHistory'/);
  assert.doesNotMatch(history, /<ScreenHeader|<Screen /);
});

test('History uses nested Periods and Graph with targeted refresh and retained workspace state', () => {
  assert.match(history, /useWorkspacePosition<'periods' \| 'graph'>\('reportHistorySubtab', 'periods'\)/);
  assert.match(history, /<PanelTabs level="nested" label="Budget history view"/);
  assert.match(history, /value: 'periods', label: 'Periods'.*value: 'graph', label: 'Graph'/s);
  assert.match(workspace, /refreshControl=\{mode === 'history' \? history.refreshControl : refreshControl\}/);
  assert.match(workspace, /enabled: visitedHistory, active: mode === 'history', onOpen: onOpenBudget/);
  assert.match(history, /getHistory\(baseline.offset, controller.signal\)/);
  assert.match(history, /activeRef.current\) onOpen\(actual\)/);
  assert.match(workspace, /mode === 'history' && styles.hidden/);
});

import ts from 'typescript';
import * as reportPresentation from '../src/features/reports/viewmodels/reportPresentation.ts';

function evaluateReport(path, modules) {
  const module = { exports: {} };
  const sourceText = source('features/reports/presentation/' + path);
  const js = ts.transpileModule(sourceText, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const element = (type, props) => ({ type, props });
  new Function('require', 'exports', 'module', js)((key) => {
    if (key.endsWith('/useWorkspacePosition')) return { useWorkspacePosition: (_, initial) => modules.react.useState(initial) };
    if (key === 'react/jsx-runtime') return { jsx: element, jsxs: element, Fragment: 'Fragment' };
    if (key === 'react-native') return { View: 'View', Text: 'Text', StyleSheet: { create: (styles) => styles } };
    if (key.includes('AppThemeProvider')) return { useAppTheme: () => ({ colors: {} }) };
    if (key.includes('layoutTokens')) return { spacing: {}, typography: {} };
    return modules[key.split('/').at(-1)] ?? new Proxy({}, { get: (_, member) => String(member) });
  }, module.exports, module);
  return module.exports;
}

function localHooks() {
  let i = 0;
  const slots = [];
  return {
    reset() { i = 0; },
    useState(initial) { const key = i++; if (!(key in slots)) slots[key] = initial; return [slots[key], (v) => { slots[key] = v; }]; },
    useRef(initial) { const key = i++; if (!(key in slots)) slots[key] = { current: initial }; return slots[key]; },
    useCallback(fn) { return fn; },
    useEffect() {},
  };
}

function find(node, pred) {
  if (Array.isArray(node)) return node.map((child) => find(child, pred)).find(Boolean);
  if (node && typeof node === 'object') return pred(node) ? node : find(node.props?.children, pred);
  return undefined;
}

test('tapping History uses its refresh action and keeps the same report period when switching back', () => {
  const hooks = localHooks();
  let historyRefreshes = 0, snapshotRefreshes = 0;
  const selected = { id: 7, month: '2026-05-01', periodStartDate: '2026-05-01', periodEndDate: '2026-05-31' };
  let activatedHistory;
  const { BudgetReportSnapshotView } = evaluateReport('BudgetReportSnapshotView.tsx', {
    react: hooks,
    BudgetReportHistoryView: { useBudgetReportHistory: ({ enabled, active }) => {
      activatedHistory = enabled && active;
      return { content: { type: 'History', props: {} }, refreshControl: () => historyRefreshes++ };
    } },
    useLoadBoundary: { useLoadBoundary: () => ({ activity: 'idle', refresh: () => snapshotRefreshes++,
      data: { periods: [selected], selectedPeriodId: 7, selectedPeriodMonth: selected.month, selectedPeriodItems: [] } }) },
    useLoadRefreshControl: { useLoadRefreshControl: (_, fn) => fn },
    budgetReportSnapshot: { budgetReportSnapshot: () => ({ priority: [] }) },
    reportPresentation,
  });
  const render = () => { hooks.reset(); return BudgetReportSnapshotView({ client: {}, budgets: {}, onBack() {}, onOpenBudget() {} }); };
  const tabs = (tree) => find(tree, (node) => node.type === 'PanelTabs');
  const month = (tree) => reportPresentation.reportMonth(find(tree, (node) => node.type === 'ReportPeriodSelector').props.period.month);
  const original = render();
  assert.equal(activatedHistory, false);
  assert.equal(month(original), 'May 2026');
  tabs(original).props.onChange('history');
  const showingHistory = render();
  assert.equal(activatedHistory, true);
  assert.ok(find(showingHistory, (node) => node.type === 'History'));
  showingHistory.props.refreshControl();
  assert.equal(historyRefreshes, 1);
  assert.equal(snapshotRefreshes, 0);
  tabs(showingHistory).props.onChange('snapshot');
  const reverted = render();
  assert.equal(month(reverted), 'May 2026');
  reverted.props.refreshControl();
  assert.equal(snapshotRefreshes, 1);
});

test('selecting an older Period opens the matching budget by both ID and month and retains Graph selection', async () => {
  const hooks = localHooks();
  const row = { budgetId: 7, month: '2026-05-01', periodStartDate: '2026-05-01',
    periodEndDate: '2026-05-31', target: 10, spent: 5, variance: 5, usagePercent: 50 };
  const exact = { id: 7, month: row.month };
  let finish;
  const opened = new Promise((resolve) => { finish = resolve; });
  const { useBudgetReportHistory } = evaluateReport('BudgetReportHistoryView.tsx', {
    react: hooks,
    useLoadBoundary: { useLoadBoundary: () => ({ activity: 'idle', data: { rows: [row], offset: 1, total: 1 } }) },
    useLoadRefreshControl: { useLoadRefreshControl: (_, callback) => callback },
    budgetReportSnapshot: { budgetReportStatus: () => undefined },
    mergeReportHistory: { reportHistoryKey: ({ budgetId }) => String(budgetId) },
    reportPresentation,
  });
  const render = (active) => {
    hooks.reset();
    return useBudgetReportHistory({ client: {}, budgets: { getBudgetPeriod: async (id, month) => id === exact.id && month === exact.month ? exact : null }, enabled: true, active, onOpen: finish }).content;
  };
  const tab = (tree) => find(tree, (node) => node.type === 'PanelTabs');
  const original = render(true);
  assert.equal(tab(original).props.value, 'periods');
  find(original, (node) => node.type === 'ReportHistoryCard').props.onPress();
  assert.equal(await opened, exact);
  tab(render(true)).props.onChange('graph');
  assert.equal(tab(render(false)).props.value, 'graph');
  assert.ok(find(render(true), (node) => node.type === 'ReportHistoryGraph'));
  assert.equal(find(render(true), (node) => node.type === 'ReportHistoryCard'), undefined);
});
