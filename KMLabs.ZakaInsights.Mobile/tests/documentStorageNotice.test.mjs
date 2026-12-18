import assert from 'node:assert/strict';
import test from 'node:test';
import { documentStorageNotice, loadDocumentStorageFeatures } from '../src/features/documents/services/documentStorageNotice.ts';

const flags = [
  { name: 'PersistPaySlipDocuments', enabled: false },
  { name: 'PersistBankStatementDocuments', enabled: true },
  { name: 'PersistTransactionImportDocuments', enabled: false },
  { name: 'PersistBenefitStatementDocuments', enabled: false },
  { name: 'PersistBudgetReportDocuments', enabled: false },
];

test('only the selected document type with a confirmed false flag shows an import notice', () => {
  const imported = documentStorageNotice('payslips', flags);
  assert.equal(imported.title, 'Document storage is disabled by your administrator.');
  assert.equal(imported.message, 'Files will be discarded after processing.');
  assert.equal(documentStorageNotice('statements', flags), undefined);
  assert.deepEqual(documentStorageNotice('transactions', flags), imported);
  assert.deepEqual(documentStorageNotice('benefits', flags), imported);
  assert.equal(documentStorageNotice('payslips', []), undefined);
  assert.equal(documentStorageNotice('payslips', undefined), undefined);
  assert.equal(documentStorageNotice('payslips', flags, true), undefined);
  assert.equal(documentStorageNotice('payslips', [
    { name: 'PersistPaySlipDocuments', enabled: 'false' },
  ]), undefined);
  assert.equal(documentStorageNotice('payslips', [...flags, { name: 'PersistPaySlipDocuments', enabled: true }]), undefined);
});

test('disabled budget retention does not imply that generated reports can’t be downloaded', () => {
  assert.match(documentStorageNotice('budgets', flags).message, /You can still download them\./);
});

test('loads confirmed feature data from the authenticated request and rejects inconclusive responses', async () => {
  const signal = new AbortController().signal;
  const http = { request: async (...args) => {
    assert.deepEqual(args, ['/api/features', 'GET', undefined, signal]);
    return { ok: true, body: JSON.stringify({ success: true, data: flags }) };
  } };
  assert.deepEqual(await loadDocumentStorageFeatures(http, signal), flags);
  await assert.rejects(loadDocumentStorageFeatures({ request: async () => ({ ok: false }) }, signal));
  await assert.rejects(loadDocumentStorageFeatures({ request: async () => ({ ok: true, body: '{}' }) }, signal));
});
