import assert from 'node:assert/strict';
import test from 'node:test';
import { uploadImportPath, defaultProviderId, uploadTypeDetails } from '../src/features/uploads/models/uploadOptions.ts';
import { queueFileType } from '../src/features/uploads/models/uploadQueue.ts';

test('petrol-card upload uses the same constrained PDF queue and the existing Standard Bank endpoint', () => {
  const file = { uri: 'file://fixture.pdf', name: 'fixture.pdf', mimeType: 'application/pdf', size: 500 };
  assert.equal(defaultProviderId('benefits'), 'StandardBank');
  assert.deepEqual(uploadTypeDetails.benefits.mimeTypes, ['application/pdf']);
  assert.equal(uploadImportPath('benefits', 'StandardBank'), '/api/benefits/PetrolCard/import/StandardBank');
  assert.equal(uploadImportPath('benefits', 'Sage'), undefined);
  assert.equal(uploadImportPath('payslips', 'StandardBank'), undefined);
  assert.equal(queueFileType('benefits', file), 'application/pdf');
  assert.equal(queueFileType('benefits', { ...file, name: 'payment.csv', mimeType: 'text/csv' }), null);
  assert.equal(queueFileType('benefits', { ...file, size: 0 }), null);
});
