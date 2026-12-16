import assert from 'node:assert/strict';
import test from 'node:test';
import { documentPdfPath, isDocumentPdf } from '../src/features/documents/viewmodels/documentPdf.ts';

test('stored PDFs use exact integer IDs and never fall back to generated routes', () => {
  assert.equal(documentPdfPath({ id: '42', isStored: true }), '/api/documents/stored/42');
  assert.equal(documentPdfPath({ id: '../42', isStored: true }), undefined);
  assert.equal(isDocumentPdf(new Uint8Array([37, 80, 68, 70, 45]).buffer), true);
  assert.equal(isDocumentPdf(new TextEncoder().encode('not a PDF').buffer), false);
});

test('generated document routes stay separate and selected filenames are preserved safely', async () => {
  const { pdfExportName } = await import('../src/features/documents/viewmodels/documentPdf.ts');
  assert.equal(documentPdfPath({ id: 'budget-6-2026-01', isStored: false }), '/api/documents/budget-6-2026-01');
  assert.equal(documentPdfPath({ id: '../budget', isStored: false }), undefined);
  assert.equal(pdfExportName('Budget January 2026.PDF'), 'Budget January 2026.PDF');
  assert.equal(pdfExportName('../Spend.pdf'), 'Spend.pdf');
  assert.equal(pdfExportName('..'), 'ZakaInsights.pdf');
});
