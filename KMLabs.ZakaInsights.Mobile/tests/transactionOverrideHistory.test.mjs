import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { LoadController } from '../src/shared/feedback/LoadController.ts';
import { describeOverrideHistory, formatOverrideHistoryDate, loadOverrideHistory, overrideHistoryKey } from '../src/features/transactions/viewmodels/transactionOverrideHistory.ts';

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
const record = { originalDescription: 'WOOLWORTHS FOOD', originalCategory: 'Groceries' };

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
  assert.equal(controller.getSnapshot().failure.kind, 'connection');
  await controller.refresh();
  assert.deepEqual(controller.getSnapshot().data, rows.slice(0, 1));
  assert.equal(controller.getSnapshot().failure, null);
  assert.deepEqual(calls.map(([provider, id]) => [provider, id]), [['Bank A/1', 41], ['Bank A/1', 41], ['Bank A/1', 41]]);
  assert.equal(new Set(calls.map((call) => call[2])).size, 3);
  controller.deactivate();
});
