import assert from 'node:assert/strict';
import test from 'node:test';
import { defaultProviderId, supportsUploadProvider, uploadProviders, uploadTypeDetails } from '../src/features/uploads/models/uploadOptions.ts';

test('the import selector exposes only real mode/provider combinations', () => {
  assert.deepEqual(uploadProviders.statements.map(({ id }) => id), ['capitec', 'discovery']);
  assert.deepEqual(uploadProviders.transactions.map(({ id }) => id), ['discovery']);
  assert.deepEqual(uploadProviders.payslips.map(({ id }) => id), ['Sage']);
  assert.equal(defaultProviderId('transactions'), 'discovery');
  assert.equal(supportsUploadProvider('transactions', 'capitec'), false);
  assert.equal(supportsUploadProvider('payslips', 'discovery'), false);
});

test('CSV and PDF mode labels and native MIME filters remain separate', () => {
  assert.equal(uploadTypeDetails.transactions.format, 'CSV transaction exports');
  assert.ok(uploadTypeDetails.transactions.mimeTypes.includes('text/csv'));
  assert.deepEqual(uploadTypeDetails.payslips.mimeTypes, ['application/pdf']);
  assert.deepEqual(uploadTypeDetails.statements.mimeTypes, ['application/pdf']);
});
