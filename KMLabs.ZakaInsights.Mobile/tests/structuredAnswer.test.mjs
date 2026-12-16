import assert from 'node:assert/strict';
import test from 'node:test';
import { chatDestination, exactChatTransactions, referencedQueries, tableRows } from '../src/features/chat/viewmodels/structuredAnswer.ts';

test('only known application routes or exact provider, date and ID combinations may open', () => {
  assert.equal(chatDestination('https://example.test', []), undefined);
  assert.equal(chatDestination(0, []), undefined);
  assert.equal(chatDestination(0, [{ provider: 'Capitec', transactionId: 7, date: '2026-02-30' }]), undefined);
  assert.deepEqual(chatDestination(1, []), { page: 'budgets' });
  const scope = chatDestination('Transactions', [{ provider: 'capitec', transactionId: 7, date: '2026-05-01T09:00:00' }]);
  assert.equal(referencedQueries(scope.references)[0].filter.fromDate, '2026-05-01');
  const exact = { provider: 'Capitec', id: 7, date: '2026-05-01T13:00:00' };
  assert.deepEqual(exactChatTransactions(scope.references, [{ ...exact, date: '2026-05-02' }, { ...exact, provider: 'Discovery' }, exact]), [exact]);
});

test('structured tables display only complete plain text rows', () => {
  assert.deepEqual(tableRows(['Name', 'Amount'], [{ values: ['Test', 'R20'] }, { values: ['Bad'] }, { values: ['Bad', 1] }]), [['Test', 'R20']]);
});
