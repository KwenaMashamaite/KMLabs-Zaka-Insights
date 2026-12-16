import assert from 'node:assert/strict';
import test from 'node:test';
import { filterDocumentLibrary, libraryDocumentGroup } from '../src/features/documents/viewmodels/filterDocumentLibrary.ts';

const budget = { id: '1', name: 'Budget', description: 'December report', fileName: 'december.pdf', kind: 'Budget', isStored: false };
const payslip = { ...budget, name: 'Payroll', description: 'Sage November', fileName: 'slip.pdf', kind: 2, isStored: true };
const statement = { ...budget, kind: 3, isStored: true };
test('library uses real document kind and storage identity and searches name, file and description', () => {
  const queued = { ...budget, kind: 'Queued' };
  assert.equal(libraryDocumentGroup(queued), undefined);
  assert.equal(libraryDocumentGroup({ ...payslip, isStored: false }), undefined);
  assert.deepEqual(filterDocumentLibrary([budget, payslip, statement, queued], 'budgets', ' december '), [budget]);
  assert.deepEqual(filterDocumentLibrary([budget, payslip, statement], 'payslips', 'sage slip.pdf'), [payslip]);
  assert.deepEqual(filterDocumentLibrary([statement], 'statements', ''), [statement]);
});
