import assert from 'node:assert/strict';
import test from 'node:test';
import { documentPdfPath, isDocumentPdf } from '../src/features/documents/viewmodels/documentPdf.ts';

test('stored PDFs use exact integer IDs and never fall back to generated routes', () => {
  assert.equal(documentPdfPath({ id: '42', isStored: true }), '/api/documents/stored/42');
  assert.equal(documentPdfPath({ id: '../42', isStored: true }), undefined);
  assert.equal(isDocumentPdf(new Uint8Array([37, 80, 68, 70, 45]).buffer), true);
  assert.equal(isDocumentPdf(new TextEncoder().encode('not a PDF').buffer), false);
});
