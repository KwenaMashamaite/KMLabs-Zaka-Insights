import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { LoadController } from '../src/shared/feedback/LoadController.ts';
import { saveTransactionDescription, revertTransactionDescription } from '../src/features/transactions/viewmodels/transactionDescriptionOperations.ts';
import { ledgerRowKey, searchLedger } from '../src/features/transactions/viewmodels/transactionLedgerPresentation.ts';

async function importCompiled(path, replacements) {
  const source = await readFile(new URL(path, import.meta.url), 'utf8');
  let compiled = ts.transpileModule(source, {
    compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
  }).outputText;
  for (const [from, to] of replacements) {
    compiled = compiled.replace(from, JSON.stringify(new URL(to, import.meta.url).href));
  }
  return import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));
}

const { TransactionsApiClient } = await importCompiled(
  '../src/features/transactions/services/TransactionsApiClient.ts',
  [["'../../../shared/http/ApiHttpError'", '../src/shared/http/ApiHttpError.ts']],
);
const { replaceTransaction } = await importCompiled(
  '../src/features/transactions/viewmodels/transactionDescriptionChanges.ts',
  [["'./transactionLedgerPresentation'", '../src/features/transactions/viewmodels/transactionLedgerPresentation.ts']],
);

function transaction(overrides = {}) {
  return {
    provider: 'Bank A', id: 17, accountNumber: '12345678', date: '2026-11-18T10:00:00Z',
    description: 'MARKET', originalDescription: 'MARKET', descriptionOverride: null,
    category: 'Groceries', originalCategory: 'Groceries', categoryOverride: null,
    moneyOut: 125.25, moneyIn: null, fee: 2, balance: 900,
    isSplitParent: false, isMatchedInternalTransfer: false, ...overrides,
  };
}

function response(data, status = 200) {
  return { ok: status === 200, status, statusText: 'OK', contentType: 'application/json',
    body: JSON.stringify({ success: status === 200, message: status === 200 ? 'Saved' : 'Unavailable', data }) };
}

for (const matching of [false, true]) {
  test('saving description sends the selected ' + (matching ? 'matching' : 'single') + ' scope and returns the server transaction', async () => {
    const original = transaction({ provider: 'Bank A/1' });
    const updated = transaction({ provider: 'Bank A/1', description: 'Weekly shop', descriptionOverride: 'Weekly shop' });
    const signal = new AbortController().signal;
    const calls = [];
    const client = new TransactionsApiClient({ async request(...args) { calls.push(args); return response(updated); } });
    assert.deepEqual(calls, []);
    const result = await saveTransactionDescription(client, original, '  Weekly shop  ', matching, signal);
    assert.deepEqual(result, updated);
    assert.deepEqual(calls, [[
      '/api/financial-data/providers/Bank%20A%2F1/transactions/17/description-override',
      'PUT', { description: 'Weekly shop', applyToMatchingTransactions: matching }, signal,
    ]]);
  });

  test('reverting description sends the confirmed ' + (matching ? 'matching' : 'single') + ' scope', async () => {
    const original = transaction({ description: 'Weekly shop', descriptionOverride: 'Weekly shop' });
    const restored = transaction();
    const signal = new AbortController().signal;
    const calls = [];
    const client = new TransactionsApiClient({ async request(...args) { calls.push(args); return response(restored); } });
    assert.deepEqual(calls, []);
    assert.deepEqual(await revertTransactionDescription(client, original, matching, signal), restored);
    assert.deepEqual(calls, [[
      '/api/financial-data/providers/Bank%20A/transactions/17/description-override?applyToMatchingTransactions=' + matching,
      'DELETE', undefined, signal,
    ]]);
  });
}

test('invalid input and a cancelled draft perform no write; a failed save can retry the same draft', async () => {
  const calls = [];
  const original = transaction();
  let draft = '  Weekly shop  ';
  const signal = new AbortController().signal;
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    return calls.length === 1 ? response(null, 503)
      : response(transaction({ description: 'Weekly shop', descriptionOverride: 'Weekly shop' }));
  } });
  await assert.rejects(saveTransactionDescription(client, original, '   ', false, signal), /Description is required/);
  // Closing the editor discards its draft without invoking the save operation.
  draft = '';
  assert.equal(calls.length, 0);
  draft = '  Weekly shop  ';
  await assert.rejects(saveTransactionDescription(client, original, draft, true, signal), /temporarily unavailable/i);
  assert.equal(draft, '  Weekly shop  ');
  assert.equal(original.descriptionOverride, null);
  const result = await saveTransactionDescription(client, original, draft, true, signal);
  assert.equal(result.descriptionOverride, 'Weekly shop');
  assert.deepEqual(calls[0], calls[1]);
});

test('a confirmed change updates only the selected provider row and survives a failed refresh', async () => {
  const first = transaction({ descriptionOverride: 'Old name', description: 'Old name' });
  const other = transaction({ provider: 'Bank B' });
  const updated = transaction({ descriptionOverride: 'New name', description: 'New name' });
  const filter = { month: '2026-11', providers: ['Bank A', 'Bank B'] };
  let fail = false;
  const controller = new LoadController(async () => {
    if (fail) { throw new TypeError('Network request failed'); }
    return { filter, transactions: [first, other] };
  });
  await controller.activate();
  assert.deepEqual(searchLedger([first, other], 'Old name'), [first]);
  controller.updateData((data) => ({ ...data, transactions: replaceTransaction(data.transactions, updated) }));
  fail = true;
  await controller.refresh();
  const retained = controller.getSnapshot();
  assert.equal(retained.failure.kind, 'network');
  assert.equal(retained.data.filter, filter);
  assert.deepEqual(retained.data.transactions, [updated, other]);
  assert.deepEqual(searchLedger(retained.data.transactions, 'Old name', ledgerRowKey(updated)), [updated]);
  assert.deepEqual(searchLedger(retained.data.transactions, 'New name'), [updated]);
});

test('a confirmed update discards an older in-flight refresh', async () => {
  let resolve;
  let calls = 0;
  let oldSignal;
  const controller = new LoadController(async (signal) => {
    if (++calls === 1) { return 'original'; }
    oldSignal = signal;
    return new Promise((done) => { resolve = done; });
  });
  await controller.activate();
  const pending = controller.refresh();
  await Promise.resolve();
  controller.updateData(() => 'updated');
  assert.equal(oldSignal.aborted, true);
  resolve('stale');
  await pending;
  assert.equal(controller.getSnapshot().data, 'updated');
});
