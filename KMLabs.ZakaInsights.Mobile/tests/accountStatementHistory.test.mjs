import assert from 'node:assert/strict';
import test from 'node:test';
import { accountStatementHistory, statementLedgerScope } from '../src/features/accounts/viewmodels/accountStatementHistory.ts';

test('imported periods never fabricate PDFs, and ambiguous retained identifiers fail closed', () => {
  const rows = accountStatementHistory({ statementMonths: ['2026-01-01', '2026-02-01'],
    statementHistory: [{ month: '2026-02-01', documentId: 4 }, { month: '2026-02-01', documentId: 6 }, { month: '2026-03-01', documentId: 7 }] });
  assert.deepEqual(rows.map(({ month, documentId }) => [month, documentId]), [['2026-03', 7], ['2026-02', undefined], ['2026-01', undefined]]);
});
test('statement ledger filters retain the exact provider, account and calendar month', () => {
  const identity = { provider: 'Capitec', accountNumber: 'test-1' };
  const filter = statementLedgerScope(identity, '2024-02', { month: '2026-01' });
  assert.deepEqual(filter.accountSelections, [identity]);
  assert.deepEqual(filter.providers, ['Capitec']);
  assert.deepEqual(filter.accountNumbers, ['test-1']);
  assert.equal(filter.fromDate, '2024-02-01');
  assert.equal(filter.toDate, '2024-02-29');
});
