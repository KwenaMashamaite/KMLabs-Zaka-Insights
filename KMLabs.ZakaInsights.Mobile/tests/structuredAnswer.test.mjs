import assert from 'node:assert/strict';
import test from 'node:test';
import { chatDestination, exactChatTransactions, financialWriteDestinations, referencedQueries, tableRows } from '../src/features/chat/viewmodels/structuredAnswer.ts';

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

test('write destinations accept exact typed records only', () => {
  const period = { kind: 1, recordId: 23, period: '2026-12-01' };
  const item = { kind: 2, recordId: 29, parentId: 23, period: '2026-12-01' };
  const transaction = { kind: 3, recordId: 41, provider: 'Capitec', period: '2026-12-04' };
  const goal = { kind: 4, recordId: 21 };
  const target = { kind: 5, recordId: 25, parentId: 21 };
  const actual = financialWriteDestinations([period, item, item, transaction, goal, target, { ...item, parentId: null },
    { ...item, period: '2026-02-30' }, { ...period, recordId: 0 }, { ...transaction, provider: 'Unknown' },
    { ...goal, period: '2026-12-01' }, { ...target, parentId: -1 }, { href: 'https://untrusted.invalid' }]);
  assert.deepEqual(actual, [{ ...period, parentId: undefined }, item, { ...transaction, parentId: undefined },
    { ...goal, period: undefined, parentId: undefined }, { ...target, period: undefined }]);
});
