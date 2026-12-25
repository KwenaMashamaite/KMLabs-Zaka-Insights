import assert from 'node:assert/strict';
import test from 'node:test';
import { registerHooks } from 'node:module';
registerHooks({ resolve(specifier, context, next) {
  if (specifier.startsWith('.') && !/\.[a-z]+$/i.test(specifier)) return next(specifier + '.ts', context);
  return next(specifier, context);
} });
const { filterDocumentLibrary, libraryDocumentGroup, groupDocumentLibrary, documentRow, documentPeriod } = await import('../src/features/documents/viewmodels/filterDocumentLibrary.ts');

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

test('budget and payslip sections are grouped by represented year, newest first', () => {
  const november = { ...budget, id: 'nov', name: 'Budget | November 2026', periodStart: '2026-10-25T00:00:00', periodEnd: '2026-11-23T00:00:00' };
  const october = { ...november, id: 'oct', name: 'Budget | October 2026', periodEnd: '2026-10-24' };
  const older = { ...november, id: 'old', name: 'Budget | December 2025', periodEnd: '2025-12-24' };
  const grouped = groupDocumentLibrary([older, october, november], 'budgets');
  assert.deepEqual(grouped.map(g => [g.label, g.documents.map(d => d.id)]), [['2026', ['nov', 'oct']], ['2025', ['old']]]);
  assert.equal(documentRow(november).title, 'November 2026');
  assert.equal(documentPeriod(november), '25 Oct – 23 Nov');
  assert.equal(documentPeriod(november, true), '25 Oct – 23 Nov 2026');
});
test('statements use the represented month, provider logo identity and masked linked account only', () => {
  const item = { ...statement, name: 'Statement | November 2026', description: 'Capitec Bank · 25 Oct 2026 - 2 Dec 2026',
    periodStart: '2026-10-25', periodEnd: '2026-12-02', documentMonth: '2026-11-01', provider: 'Capitec',
    accountType: 'Transaction account', accountLastFour: '7489' };
  assert.equal(groupDocumentLibrary([item], 'statements')[0].label, 'November 2026');
  assert.deepEqual(documentRow(item), { title: 'Capitec Bank', subtitle: 'Transaction account · •••• 7489', provider: 'Capitec', period: '25 Oct – 2 Dec 2026' });
  assert.equal(filterDocumentLibrary([item], 'statements', 'transaction 7489').length, 1);
  assert.equal(documentRow({ ...item, accountType: null, accountLastFour: null }).subtitle, '25 Oct – 2 Dec 2026');
  assert.ok(!documentRow({ ...item, accountLastFour: '1234567489' }).subtitle.includes('123456'));
});
test('older server metadata remains usable and invalid month is not fabricated', () => {
  const row = { ...payslip, name: 'Payslip | June 2026', description: 'Sage Payroll · June 2026', periodStart: '2026-06-01', periodEnd: '2026-06-30' };
  assert.equal(documentRow(row).title, 'June 2026');
  assert.equal(documentRow(row).subtitle, 'Sage Payroll');
  assert.equal(groupDocumentLibrary([row], 'payslips')[0].label, '2026');
  assert.equal(groupDocumentLibrary([budget], 'budgets')[0].label, 'Other documents');
});
