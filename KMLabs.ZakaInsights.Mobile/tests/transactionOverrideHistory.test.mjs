import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { LoadController } from '../src/shared/feedback/LoadController.ts';
import { describeOverrideHistory, formatOverrideHistoryDate, formatOverrideHistoryTime, formatOverrideHistoryTimestamp, groupOverrideHistory, loadOverrideHistory, overrideHistoryKey } from '../src/features/transactions/viewmodels/transactionOverrideHistory.ts';

const source = await readFile(new URL('../src/features/transactions/services/TransactionsApiClient.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText.replace("'../../../shared/http/ApiHttpError'", JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href));
const { TransactionsApiClient } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));

const rows = [
  { id: 9, field: 'Description', previousValue: null, newValue: 'Weekly groceries', changedAtUtc: '2026-12-14T15:42:00Z' },
  { id: 8, field: 'Category', previousValue: 'Household', newValue: null, changedAtUtc: '2026-12-14T15:42:00Z' },
  { id: 4, field: 'Description', previousValue: 'Coffee', newValue: 'Black coffee', changedAtUtc: '2025-12-13T09:10:00Z' },
];
const record = { date: '2026-12-14', originalDescription: 'WOOLWORTHS FOOD', originalCategory: 'Groceries' };

test('history uses the selected provider and record without changing server chronology or values', async () => {
  const signal = new AbortController().signal;
  const calls = [];
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    return { ok: true, status: 200, statusText: 'OK', contentType: 'application/json',
      body: JSON.stringify({ success: true, data: rows }) };
  } });
  const data = await loadOverrideHistory(client, 'Bank A/1', 41, signal);
  assert.deepEqual(data, rows);
  assert.deepEqual(data.map((entry) => entry.id), [9, 8, 4]);
  assert.deepEqual(calls, [[
    '/api/financial-data/providers/Bank%20A%2F1/transactions/41/override-history', 'GET', undefined, signal,
  ]]);
  assert.notEqual(overrideHistoryKey('Bank A/1', 41), overrideHistoryKey('Bank B', 41));
});

test('a changed value and a reversion show the actual before and after values', () => {
  assert.deepEqual(describeOverrideHistory(rows[0], record), {
    label: 'Description changed', previous: 'WOOLWORTHS FOOD', next: 'Weekly groceries',
  });
  assert.deepEqual(describeOverrideHistory(rows[1], record), {
    label: 'Category reverted', previous: 'Household', next: 'Groceries',
  });
  assert.deepEqual(describeOverrideHistory(rows[2], record), {
    label: 'Description changed', previous: 'Coffee', next: 'Black coffee',
  });
  assert.equal(describeOverrideHistory(rows[1], { originalDescription: '', originalCategory: '' }).next, 'Original value');
  assert.match(formatOverrideHistoryDate(rows[2].changedAtUtc), /2025/);
  assert.equal(formatOverrideHistoryDate('invalid'), 'Date unavailable');
});

test('an empty history is different from an incomplete response', async () => {
  const signal = new AbortController().signal;
  assert.deepEqual(await loadOverrideHistory({ getOverrideHistory: async () => [] }, 'Bank', 1, signal), []);
  for (const bad of [{}, [null], [{ ...rows[0], newValue: 42 }]]) {
    await assert.rejects(loadOverrideHistory({ getOverrideHistory: async () => bad }, 'Bank', 1, signal), /incomplete/);
  }
});

test('a failed refresh retains the current record and rows and retry uses the same request', async () => {
  const calls = [];
  const client = { async getOverrideHistory(provider, id, signal) {
    calls.push([provider, id, signal]);
    if (calls.length === 2) throw new TypeError('Network request failed');
    return calls.length === 1 ? rows : rows.slice(0, 1);
  } };
  const controller = new LoadController((signal) => loadOverrideHistory(client, 'Bank A/1', 41, signal));
  await controller.activate();
  await controller.refresh();
  assert.deepEqual(controller.getSnapshot().data, rows);
  assert.equal(controller.getSnapshot().failure.kind, 'network');
  await controller.refresh();
  assert.deepEqual(controller.getSnapshot().data, rows.slice(0, 1));
  assert.equal(controller.getSnapshot().failure, null);
  assert.deepEqual(calls.map(([provider, id]) => [provider, id]), [['Bank A/1', 41], ['Bank A/1', 41], ['Bank A/1', 41]]);
  assert.equal(new Set(calls.map((call) => call[2])).size, 3);
  controller.deactivate();
});

test('groups timeline entries by local day without reordering tied events or dropping invalid dates', () => {
  const groups = groupOverrideHistory([...rows, { ...rows[2], id: 3, changedAtUtc: 'invalid' }]);
  assert.deepEqual(groups.map(({ entries }) => entries.map(({ id }) => id)), [[9, 8], [4], [3]]);
  assert.match(groups[0].day, /2026/);
  assert.match(groups[1].day, /2025/);
  assert.equal(groups[2].day, 'Date unavailable');
  assert.match(formatOverrideHistoryTime(rows[0].changedAtUtc), /^\d{2}:\d{2}$/);
  assert.equal(formatOverrideHistoryTime('invalid'), 'Time unavailable');
});

const screenSource = await readFile(new URL('../src/features/transactions/presentation/screens/OverrideHistoryView.tsx', import.meta.url), 'utf8');
const screenJs = ts.transpileModule(screenSource, {
  compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
}).outputText;
const jsx = (type, props) => ({ type, props });
const ui = (name) => ({ [name]: name });
function renderHistory(data, onBack, transaction = record) {
  const module = { exports: {} };
  const mocks = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { Text: 'Text', View: 'View', StyleSheet: { create: (styles) => styles, hairlineWidth: 1 } },
    'kmlabs.components.reactnative': ui('InformationHelp'),
    '../../../../shared/components/ControlIcon': ui('ControlIcon'),
    '../../../../shared/components/Panel': ui('Panel'),
    '../../../../shared/components/Screen': ui('Screen'),
    '../../../../shared/components/ScreenHeader': ui('ScreenHeader'),
    '../../../../shared/feedback/LoadBoundary': ui('LoadBoundary'),
    '../../../../shared/feedback/useLoadRefreshControl': { useLoadRefreshControl: () => 'RefreshControl' },
    '../../../../theme/AppThemeProvider': { useAppTheme: () => ({ colors: {} }) },
    '../../../../theme/layoutTokens': { radius: { pill: 999 }, spacing: { xs: 4, sm: 8, md: 12 }, typography: {} },
    '../../viewmodels/transactionOverrideHistory': { describeOverrideHistory, formatOverrideHistoryDate, formatOverrideHistoryTime, formatOverrideHistoryTimestamp, groupOverrideHistory },
    '../../viewmodels/useOverrideHistoryViewModel': { useOverrideHistoryViewModel: () => ({ data, refresh: () => {} }) },
    '../components/TransactionSummaryCard': ui('TransactionSummaryCard'),
  };
  new Function('require', 'module', 'exports', screenJs)((name) => {
    assert.ok(name in mocks, name);
    return mocks[name];
  }, module, module.exports);
  return module.exports.OverrideHistoryView({ client: {}, navigation: { goBack: onBack }, transaction });
}

function* walkHistory(node) {
  if (Array.isArray(node)) {
    for (const child of node) yield* walkHistory(child);
  } else if (node && typeof node === 'object') {
    yield node;
    yield* walkHistory(node.props?.children);
  }
}

test('history presents the compact summary and dated timeline with Back and no Close footer', () => {
  let backs = 0;
  const screen = renderHistory(rows, () => { backs++; });
  assert.equal(screen.props.footer, undefined);
  screen.props.header.props.onBack();
  assert.equal(backs, 1);
  const nodes = [...walkHistory(screen)];
  assert.ok(nodes.some((node) => node.type === 'TransactionSummaryCard' && !node.props.expanded && node.props.transaction === record));
  assert.ok(nodes.some((node) => node.type === 'InformationHelp' && node.props.subject === 'override history'));
  assert.equal(nodes.filter((node) => node.type === 'Panel').length, 2);
  assert.deepEqual(nodes.filter((node) => node.type === 'ControlIcon').map(({ props }) => props.name), ['edit', 'undo', 'edit']);
  assert.ok(nodes.some((node) => node.props.accessibilityLabel === 'Previous value: Household. New value: Groceries.'));
  assert.equal([...walkHistory(renderHistory([], () => {}))].find((node) => node.type === 'LoadBoundary').props.empty, true);
});

test('override timestamps show time only for a current-day transaction and override', () => {
  const now = new Date(2026, 11, 14, 12);
  const today = new Date(2026, 11, 14, 0, 15).toISOString();
  const yesterday = new Date(2026, 11, 13, 23, 45).toISOString();
  assert.equal(formatOverrideHistoryTimestamp(today, '2026-12-14T00:00:00Z', now), '00:15');
  assert.equal(formatOverrideHistoryTimestamp(today, '2026-12-13', now), '14 Dec 2026');
  assert.equal(formatOverrideHistoryTimestamp(yesterday, '2026-12-14', now), '13 Dec 2026');
  assert.equal(formatOverrideHistoryTimestamp('invalid', '2026-12-14', now), 'Date unavailable');
});

test('history renders the date of each older change instead of a standalone time', () => {
  const screen = renderHistory(rows, () => {}, { ...record, date: '2025-12-13' });
  const timestamps = [...walkHistory(screen)].filter(({ props }) => /202[56]/.test(props.accessibilityLabel ?? ''));
  assert.deepEqual(timestamps.map(({ props }) => props.children), ['14 Dec 2026', '14 Dec 2026', '13 Dec 2025']);
});
