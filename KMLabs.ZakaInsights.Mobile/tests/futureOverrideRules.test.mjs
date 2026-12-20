import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { LoadController } from '../src/shared/feedback/LoadController.ts';
import {
  cancelFutureOverride, defaultFutureOverrideSort, displayedFutureOverrides, futureOverrideDate, futureOverrideKey,
  loadFutureOverrides, removeCancelledOverride,
} from '../src/features/transactions/viewmodels/futureOverrideRules.ts';

const source = await readFile(new URL('../src/features/transactions/services/TransactionsApiClient.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText.replace("'../../../shared/http/ApiHttpError'", JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href));
const { TransactionsApiClient } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));

const woolworths = { provider: 'Bank B', id: 12, description: 'WOOLWORTHS FOOD', category: 'Groceries',
  overrideCategory: 'Household', createdAtUtc: '2026-12-14T15:42:00Z' };
const fuel = { provider: 'Bank A/1', id: 12, description: 'Shell Fuel', category: 'Fuel',
  overrideCategory: 'Transport', createdAtUtc: '2026-12-02T09:00:00Z' };
const old = { ...fuel, id: 7, description: 'Apartment', category: 'Other', overrideCategory: 'Rent', createdAtUtc: 'invalid' };
const fixture = [woolworths, fuel, old];

test('search matches provider, imported description, source category and replacement category', () => {
  assert.deepEqual(displayedFutureOverrides(fixture, '  Bank B GROCERIES  ', defaultFutureOverrideSort), [woolworths]);
  assert.deepEqual(displayedFutureOverrides(fixture, 'shell transport', defaultFutureOverrideSort), [fuel]);
  assert.deepEqual(displayedFutureOverrides(fixture, 'does not exist', defaultFutureOverrideSort), []);
});

test('date, bank, description and category sorting is local and leaves backend rule order intact', () => {
  const sort = (field, direction) => displayedFutureOverrides(fixture, '', { field, direction });
  assert.deepEqual(sort('date', 'desc'), [woolworths, fuel, old]);
  assert.deepEqual(sort('date', 'asc'), [fuel, woolworths, old]);
  assert.deepEqual(sort('bank', 'asc'), [fuel, old, woolworths]);
  assert.deepEqual(sort('description', 'asc'), [old, fuel, woolworths]);
  assert.deepEqual(sort('category', 'asc'), [fuel, woolworths, old]);
  assert.deepEqual(fixture, [woolworths, fuel, old]);
  assert.equal(futureOverrideDate('invalid'), 'Date unavailable');
});

test('cancel deletes only the selected future provider rule, with no transaction or history request', async () => {
  const calls = [];
  const signal = new AbortController().signal;
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    return { ok: true, status: 200, statusText: 'OK', contentType: 'application/json',
      body: JSON.stringify({ success: true, data: {} }) };
  } });
  await cancelFutureOverride(client, fuel, signal);
  assert.notEqual(futureOverrideKey(fuel), futureOverrideKey(woolworths));
  assert.deepEqual(removeCancelledOverride(fixture, fuel), [woolworths, old]);
  assert.deepEqual(calls, [['/api/financial-data/providers/Bank%20A%2F1/transaction-override-rules/12', 'DELETE', undefined, signal]]);
});

test('a failed cancellation does not remove a rule and an unavailable list retains prior results', async () => {
  let reads = 0;
  const client = {
    async getOverrideRules() {
      if (++reads === 2) throw new TypeError('Network request failed');
      return fixture;
    },
    async removeOverrideRule() { throw new Error('Cannot cancel rule'); },
  };
  const controller = new LoadController((signal) => loadFutureOverrides(client, signal));
  await controller.activate();
  await assert.rejects(cancelFutureOverride(client, fuel, new AbortController().signal), /Cannot cancel rule/);
  await controller.refresh();
  assert.equal(controller.getSnapshot().failure.kind, 'network');
  assert.deepEqual(controller.getSnapshot().data, fixture);
  await controller.refresh();
  assert.equal(controller.getSnapshot().failure, null);
  assert.deepEqual(controller.getSnapshot().data, fixture);
  controller.deactivate();
});

test('the existing list endpoint distinguishes empty and malformed rule responses', async () => {
  const signal = new AbortController().signal;
  const calls = [];
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    return { ok: true, status: 200, statusText: 'OK', contentType: 'application/json',
      body: JSON.stringify({ success: true, data: [] }) };
  } });
  assert.deepEqual(await loadFutureOverrides(client, signal), []);
  assert.deepEqual(calls, [['/api/financial-data/transaction-override-rules', 'GET', undefined, signal]]);
  await assert.rejects(loadFutureOverrides({ getOverrideRules: async () => [null] }, signal), /incomplete/);
});

test('rules can be searched by the displayed bank name', () => {
  const discovery = { ...fuel, provider: 'Discovery' };
  assert.deepEqual(displayedFutureOverrides([discovery], 'Discovery Bank', defaultFutureOverrideSort), [discovery]);
});
