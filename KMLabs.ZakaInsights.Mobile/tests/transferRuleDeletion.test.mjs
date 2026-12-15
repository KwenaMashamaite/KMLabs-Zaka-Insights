import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
const source = await readFile(new URL('../src/features/transactions/services/TransactionsApiClient.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText.replace("'../../../shared/http/ApiHttpError'", JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href));
const { TransactionsApiClient } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));

test('delete targets only the selected personal rule and requires an acknowledged response', async () => {
  const calls = [];
  let body = JSON.stringify({ success: true, message: 'Deleted', data: {} });
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    return { status: 200, statusText: 'OK', body, ok: true, contentType: 'application/json' };
  } });
  const signal = new AbortController().signal;
  await assert.rejects(client.deletePersonalTransferRule(-1, signal), /Invalid/);
  assert.equal(calls.length, 0);
  await client.deletePersonalTransferRule(19, signal);
  assert.deepEqual(calls, [['/api/financial-data/transfer-rules/19', 'DELETE', undefined, signal]]);
  body = '';
  await assert.rejects(client.deletePersonalTransferRule(19, signal), /not confirmed/);
});
