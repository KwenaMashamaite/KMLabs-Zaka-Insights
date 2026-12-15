import assert from 'node:assert/strict';
import test from 'node:test';
import { isDocumentPasswordRequired, isPayslipPdf, sharePayslipPdf } from '../src/features/salary/services/payslipPdf.ts';

const encode = (text) => new TextEncoder().encode(text).buffer;
const pdf = encode('%PDF-1.7\noriginal encrypted example bytes');
const passwordResponse = encode('{"success":false,"message":"Set a document password before opening stored documents."}');

test('password setup is only offered for the specific authorized legacy PDF response', () => {
  assert.equal(isDocumentPasswordRequired(400, 'application/json; charset=utf-8', passwordResponse), true);
  assert.equal(isDocumentPasswordRequired(403, 'application/json', passwordResponse), false);
  assert.equal(isDocumentPasswordRequired(404, 'application/json', passwordResponse), false);
  assert.equal(isDocumentPasswordRequired(400, 'text/html', passwordResponse), false);
  assert.equal(isDocumentPasswordRequired(400, 'application/json', encode('{"message":"Different validation error."}')), false);
});

test('sharing accepts the actual PDF bytes, not an HTML response', () => {
  assert.equal(isPayslipPdf(pdf), true);
  assert.equal(isPayslipPdf(encode('<html>%PDF-1.7</html>')), false);
  assert.equal(isPayslipPdf(encode('')), false);
});

test('sharing writes the exact bytes and cleans up after a chooser return including cancellation', async () => {
  const calls = [];
  assert.equal(await sharePayslipPdf(pdf, {
    isAvailable: async () => true,
    write: async (bytes) => { calls.push('write'); assert.deepEqual(bytes, new Uint8Array(pdf)); },
    launch: async () => { calls.push('chooser'); },
    remove: async () => { calls.push('delete'); },
  }), 'finished');
  assert.deepEqual(calls, ['write', 'chooser', 'delete']);
});

test('unsupported sharing never writes a file; failures clean temporary bytes without exposing exceptions', async () => {
  const calls = [];
  const bridge = {
    isAvailable: async () => false,
    write: async () => { calls.push('write'); },
    launch: async () => { calls.push('chooser'); throw new Error('sensitive native exception'); },
    remove: async () => { calls.push('delete'); },
  };
  assert.equal(await sharePayslipPdf(pdf, bridge), 'unsupported');
  assert.deepEqual(calls, []);
  assert.equal(await sharePayslipPdf(pdf, { ...bridge, isAvailable: async () => true }), 'failed');
  assert.deepEqual(calls, ['write', 'chooser', 'delete']);
});
