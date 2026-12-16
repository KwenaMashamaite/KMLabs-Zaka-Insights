import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { savingsAccountDetail, savingsAccountKey, savingsAccountLabel, savingsBalances } from '../src/features/savings/viewmodels/savingsBalances.ts';
import { LoadController } from '../src/shared/feedback/LoadController.ts';

const source = await readFile(new URL('../src/features/savings/services/SavingsApiClient.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText.replace(
  "'../../../shared/http/ApiHttpError'",
  JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href),
);
const linked = compiled.replace("'../viewmodels/closeSavingsGoal'", JSON.stringify(new URL('../src/features/savings/viewmodels/closeSavingsGoal.ts', import.meta.url).href));
const { SavingsApiClient } = await import('data:text/javascript;base64,' + Buffer.from(linked).toString('base64'));

function account(overrides = {}) {
  return {
    provider: 'Discovery', accountNumber: '12344821', accountType: 'Savings',
    accountName: 'Holiday', displayName: 'Holiday savings', currentBalance: 18250,
    ...overrides,
  };
}

function response(data, status = 200) {
  return { ok: status >= 200 && status < 300, status, body: JSON.stringify(data), contentType: 'application/json' };
}

test('savings scope uses provider and account number and sums actual balances in cents', () => {
  const first = account({ currentBalance: 18250.10 });
  const second = account({ provider: 'Other bank', currentBalance: 8500.20 });
  const all = savingsBalances([first, second], null);
  assert.equal(all.total, 26750.30);
  assert.equal(all.accounts.length, 2);
  assert.notEqual(savingsAccountKey(first), savingsAccountKey(second));
  assert.ok(Math.abs(all.accounts[0].share + all.accounts[1].share - 1) < 1e-12);
  assert.equal(savingsAccountDetail(first), 'Discovery · •••• 4821');
  assert.equal(savingsAccountLabel(first), 'Holiday savings');
  assert.equal(savingsAccountLabel(account({ displayName: '', accountName: 'Fallback' })), 'Fallback');
  const selected = savingsBalances([first, second], savingsAccountKey(second));
  assert.equal(selected.total, 8500.20);
  assert.equal(selected.accounts.length, 1);
  assert.equal(selected.accounts[0].share, 1);
  assert.equal(selected.accounts[0].account.provider, 'Other bank');
});

test('zero, negative and missing selections never invent account shares', () => {
  assert.deepEqual(savingsBalances([], null), { selectionFound: true, total: 0, accounts: [] });
  const zero = savingsBalances([account({ currentBalance: 0 })], null);
  assert.equal(zero.total, 0);
  assert.equal(zero.accounts[0].share, null);
  const negative = savingsBalances([account({ currentBalance: -50 }), account({ accountNumber: '200', currentBalance: 100 })], null);
  assert.equal(negative.total, 50);
  assert.deepEqual(negative.accounts.map(({ share }) => share), [null, null]);
  assert.equal(savingsBalances([account()], 'missing').selectionFound, false);
});

test('authenticated client requests the accounts endpoint with the supplied cancellation signal', async () => {
  const signal = new AbortController().signal;
  const accounts = [account(), account({ provider: 'New provider', accountNumber: '99', currentBalance: 0 })];
  const calls = [];
  const client = new SavingsApiClient({
    request: async (...args) => { calls.push(args); return response({ success: true, data: accounts }); },
  });
  assert.deepEqual(await client.getAccounts(signal), accounts);
  assert.deepEqual(calls, [['/api/savings/accounts', 'GET', undefined, signal]]);
});

test('empty success is distinct from invalid, duplicate, failed and offline responses', async () => {
  const signal = new AbortController().signal;
  const empty = new SavingsApiClient({ request: async () => response({ success: true, data: [] }) });
  assert.deepEqual(await empty.getAccounts(signal), []);
  for (const result of [
    response(null), response({ success: false, data: [] }), response({ success: true, data: null }),
    response({ success: true, data: [account({ currentBalance: null })] }),
    response({ success: true, data: [account(), account()] }),
    response({ success: true, data: [account({ provider: '' })] }),
    { ok: true, status: 200, body: '<html>', contentType: 'text/html' },
    response({}, 503),
  ]) {
    await assert.rejects(new SavingsApiClient({ request: async () => result }).getAccounts(signal), { name: 'ApiHttpError' });
  }
  const offline = new SavingsApiClient({ request: async () => { throw Object.assign(new Error('offline'), { statusCode: 0 }); } });
  await assert.rejects(offline.getAccounts(signal), { statusCode: 0 });
});

test('refresh retains the last data and selected scope on failure, then includes newly imported accounts', async () => {
  const first = account();
  const imported = account({ provider: 'Capitec', accountNumber: '9999', currentBalance: 250 });
  let attempt = 0;
  const controller = new LoadController(async () => {
    attempt += 1;
    if (attempt === 2) { throw { statusCode: 0 }; }
    return attempt === 1 ? [first] : [first, imported];
  });
  await controller.activate();
  const selection = savingsAccountKey(first);
  const refresh = controller.refresh();
  assert.equal(controller.refresh(), refresh);
  await refresh;
  const failed = controller.getSnapshot();
  assert.equal(failed.failure.kind, 'connection');
  assert.equal(savingsBalances(failed.data, selection).total, 18250);
  await controller.refresh();
  const updated = controller.getSnapshot();
  assert.equal(updated.failure, null);
  assert.equal(savingsBalances(updated.data, null).total, 18500);
  assert.equal(savingsBalances(updated.data, selection).total, 18250);
  assert.equal(updated.data.length, 2);
  controller.deactivate();
});

test('initial failure does not become an empty success and retry can recover', async () => {
  let attempts = 0;
  const controller = new LoadController(async () => {
    attempts += 1;
    if (attempts === 1) { throw new Error('failed'); }
    return [];
  });
  const initial = controller.activate();
  assert.equal(controller.getSnapshot().activity, 'initial');
  await initial;
  assert.equal(controller.getSnapshot().data, undefined);
  assert.equal(controller.getSnapshot().failure.kind, 'request');
  await controller.refresh();
  assert.deepEqual(controller.getSnapshot().data, []);
  assert.equal(controller.getSnapshot().failure, null);
});
