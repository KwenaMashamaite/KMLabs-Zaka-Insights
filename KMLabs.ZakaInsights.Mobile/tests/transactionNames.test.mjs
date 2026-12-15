import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
const source = await readFile(new URL('../src/features/transactions/services/TransactionsApiClient.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText.replace("'../../../shared/http/ApiHttpError'", JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href));
const { TransactionsApiClient } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));

const response = (data, status = 200) => ({
  ok: status < 400, status, statusText: '',
  body: JSON.stringify({ success: status < 400, data }),
});

test('transaction names carry independent existing and future matching scopes to the selected provider', async () => {
  const calls = [];
  const signal = new AbortController().signal;
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    return response({});
  } });
  for (const existing of [false, true]) for (const future of [false, true]) {
    await client.updateName('Bank A/1', 27, {
      name: 'Groceries', applyToMatchingTransactions: existing, applyToFutureTransactions: future,
    }, signal);
  }
  assert.equal(calls.length, 4);
  for (const [index, [path, method, body, passedSignal]] of calls.entries()) {
    assert.equal(path, '/api/financial-data/providers/Bank%20A%2F1/transactions/27/name');
    assert.equal(method, 'PUT');
    assert.deepEqual(body, {
      name: 'Groceries', applyToMatchingTransactions: index >= 2, applyToFutureTransactions: index % 2 === 1,
    });
    assert.equal(passedSignal, signal);
  }
});

test('saved names load, edit and delete by exact provider and rule, and unsuccessful deletion rejects', async () => {
  const calls = [];
  const fixture = [{ provider: 'Bank B', id: 27, description: 'SHOP 123', name: 'Groceries', applyToFutureTransactions: true }];
  const signal = new AbortController().signal;
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    return response(fixture, args[1] === 'DELETE' ? 503 : 200);
  } });
  assert.deepEqual(await client.getNameRules(signal), fixture);
  await client.updateNameRule('Bank B', 27, { name: 'Market', applyToFutureTransactions: false }, signal);
  await assert.rejects(client.deleteNameRule('Bank B', 27, signal), { statusCode: 503 });
  assert.deepEqual(calls, [
    ['/api/financial-data/transaction-name-rules', 'GET', undefined, signal],
    ['/api/financial-data/providers/Bank%20B/transaction-name-rules/27', 'PUT', { name: 'Market', applyToFutureTransactions: false }, signal],
    ['/api/financial-data/providers/Bank%20B/transaction-name-rules/27', 'DELETE', undefined, signal],
  ]);
});
