import assert from 'node:assert/strict';
import test from 'node:test';
import { registerHooks } from 'node:module';
registerHooks({ resolve(specifier, context, next) {
  if (specifier.startsWith('.') && !/\.[a-z]+$/i.test(specifier)) return next(specifier + '.ts', context);
  return next(specifier, context);
} });

const { uploadProviders, uploadTypeDetails, uploadImportPath, defaultProviderId } = await import('../src/features/uploads/models/uploadOptions.ts');
const { documentStorageNotice, libraryStorageNotice } = await import('../src/features/documents/services/documentStorageNotice.ts');
const { libraryDocumentGroup, filterDocumentLibrary, groupDocumentLibrary, documentRow } = await import('../src/features/documents/viewmodels/filterDocumentLibrary.ts');

test('car finance uploads use their own supported provider PDF route', () => {
  assert.equal(defaultProviderId('carFinance'), 'volkswagen-financial-services');
  assert.deepEqual(uploadProviders.carFinance.map(provider => provider.name), ['Volkswagen Financial Services']);
  assert.deepEqual(uploadTypeDetails.carFinance.mimeTypes, ['application/pdf']);
  assert.equal(uploadImportPath('carFinance', defaultProviderId('carFinance')), '/api/loans/car-finance/import/volkswagen-financial-services');
  assert.equal(uploadImportPath('carFinance', 'capitec'), undefined);
});

test('only the car finance flag governs car finance storage notices', () => {
  const flag = { name: 'PersistCarFinanceStatementDocuments', enabled: false };
  assert.equal(documentStorageNotice('carFinance', [flag]).message, 'Files will be discarded after processing.');
  assert.match(libraryStorageNotice('carFinance', [flag]).message, /previously saved PDFs/);
  assert.equal(documentStorageNotice('carFinance', [{ ...flag, enabled: true }]), undefined);
  assert.equal(documentStorageNotice('carFinance', [{ name: 'PersistBankStatementDocuments', enabled: false }]), undefined);
});

test('retained vehicle statements are separate from bank statements and grouped by month', () => {
  const item = { id: '7', name: 'Car finance statement | January 2026', kind: 4, description: 'Volkswagen Financial Services', provider: 'Volkswagen Financial Services',
    fileName: 'sample.pdf', isStored: true, periodStart: '2026-01-01', periodEnd: '2026-01-31', documentMonth: '2026-01-01', accountType: 'Car finance', accountLastFour: '1234' };
  assert.equal(libraryDocumentGroup(item), 'carFinance');
  assert.equal(libraryDocumentGroup({ ...item, kind: 'CarFinanceStatement' }), 'carFinance');
  assert.equal(libraryDocumentGroup({ ...item, isStored: false }), undefined);
  assert.deepEqual(filterDocumentLibrary([item], 'statements', ''), []);
  assert.deepEqual(filterDocumentLibrary([item], 'carFinance', 'volkswagen 1234'), [item]);
  assert.equal(groupDocumentLibrary([item], 'carFinance')[0].label, 'January 2026');
  assert.equal(documentRow(item).subtitle, 'Car finance · •••• 1234');
});
