import assert from 'node:assert/strict';
import test from 'node:test';
import { exactPetrolStatement, sortedPetrolTransactions } from '../src/features/benefits/viewmodels/petrolStatementDetail.ts';

test('petrol-card statement selection verifies the provider, card and statement together', () => {
  const first = { provider: 'A', id: 5, statements: [{ id: 7, totalAmount: 40 }] };
  const second = { provider: 'B', id: 5, statements: [{ id: 7, totalAmount: 100 }] };
  assert.equal(exactPetrolStatement([first, second], { provider: 'b', cardId: 5, statementId: 7 }).statement.totalAmount, 100);
  assert.equal(exactPetrolStatement([first, second], { provider: 'b', cardId: 7, statementId: 7 }), null);
});

test('fuel sorting uses provider dates and keeps missing measurements last without hiding charges', () => {
  const missing = { id: 1, transactionDate: '2026-06-01', transactionTime: '10:30:00', litres: null, totalAmount: 50 };
  const other = { id: 2, transactionDate: '2026-06-01', transactionTime: '10:45:00', litres: 25, totalAmount: 700 };
  const later = { id: 3, transactionDate: '2026-06-02', litres: 10, totalAmount: 300 };
  const rows = [missing, later, other];
  assert.deepEqual(sortedPetrolTransactions(rows, 'recent').map(({ id }) => id), [3, 2, 1]);
  assert.deepEqual(sortedPetrolTransactions(rows, 'litres').map(({ id }) => id), [2, 3, 1]);
  assert.deepEqual(sortedPetrolTransactions(rows, 'lowest').map(({ id }) => id), [1, 3, 2]);
});
