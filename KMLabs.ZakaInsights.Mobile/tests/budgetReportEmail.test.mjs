import assert from 'node:assert/strict';
import test from 'node:test';
import { confirmedReportEmailQueue, selectedBudgetEmailPath } from '../src/features/documents/viewmodels/budgetReportEmail.ts';

test('only generated budget reports have an on-demand email path', () => {
  const document = { id: 'budget-5-2026-10', kind: 'Budget', isStored: false };
  assert.equal(selectedBudgetEmailPath(document), '/api/documents/budget-5-2026-10/email');
  assert.equal(selectedBudgetEmailPath({ ...document, isStored: true }), undefined);
  assert.equal(selectedBudgetEmailPath({ ...document, kind: 'Statement' }), undefined);
});

test('a queue acknowledgement is accepted only on 202 with confirmed data', () => {
  assert.equal(confirmedReportEmailQueue(202, '{"success":true,"data":true}'), true);
  assert.equal(confirmedReportEmailQueue(200, '{"success":true,"data":true}'), false);
  assert.equal(confirmedReportEmailQueue(202, '{"success":true,"data":false}'), false);
  assert.equal(confirmedReportEmailQueue(202, ''), false);
});
