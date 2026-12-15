import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { createPayslipRemoval, payslipRemovalKey } from '../src/features/salary/viewmodels/payslipRemoval.ts';

const source = await readFile(new URL('../src/features/salary/services/SalaryApiClient.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext } })
  .outputText.replace("'../../../shared/http/ApiHttpError'", JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href))
  .replace("'./payslipPdf'", JSON.stringify(new URL('../src/features/salary/services/payslipPdf.ts', import.meta.url).href));
const { SalaryApiClient } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));

const identity = { id: 42, provider: 'Sage', salaryMonth: '2026-04-01' };

test('does not delete a stale or different selected record and prevents double submission', async () => {
  const perform = createPayslipRemoval();
  const other = { ...identity, provider: 'Another provider' };
  assert.notEqual(payslipRemovalKey(identity), payslipRemovalKey(other));
  assert.equal(await perform(identity, other, () => assert.fail('wrong record')), false);
  assert.equal(await perform(identity, null, () => assert.fail('no loaded record')), false);
  let finish;
  const removal = perform(identity, identity, (id, signal) => {
    assert.equal(id, identity.id);
    assert.equal(signal.aborted, false);
    return new Promise((resolve) => { finish = resolve; });
  });
  assert.equal(await perform(identity, identity, () => assert.fail('duplicate request')), false);
  finish();
  assert.equal(await removal, true);
  assert.equal(await perform(identity, identity, () => assert.fail('already deleted')), false);
});

test('only a real API acknowledgement confirms deletion; failures leave the selected record eligible for retry', async () => {
  const signal = new AbortController().signal;
  let body = '';
  const client = new SalaryApiClient({ async request(path, method, payload, forwardedSignal) {
    assert.equal(path, '/api/salary/payslips/42');
    assert.equal(method, 'DELETE');
    assert.equal(payload, undefined);
    assert.equal(forwardedSignal.aborted, false);
    return { ok: true, status: 200, body, statusText: 'OK', contentType: 'application/json' };
  } });
  const remove = createPayslipRemoval();
  await assert.rejects(client.deletePaySlip(identity.id, signal), /not confirmed/);
  body = JSON.stringify({ success: false, message: 'Unavailable' });
  await assert.rejects(remove(identity, identity, (id, token) => client.deletePaySlip(id, token)), /not confirmed/);
  body = JSON.stringify({ success: true, message: 'Payslip deleted successfully.' });
  assert.equal(await remove(identity, identity, (id, token) => client.deletePaySlip(id, token)), true);
});
