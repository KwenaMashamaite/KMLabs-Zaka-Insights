import assert from 'node:assert/strict';
import test from 'node:test';
import { sortedPetrolTransactions } from '../src/features/benefits/viewmodels/petrolStatementDetail.ts';

test('ascending petrol metrics put zero first, preserve Web tie order, and put missing readings last', () => {
  const rows = [
    { id: 1, transactionDate: '2026-01-01', odometer: 17, litres: 10 },
    { id: 2, transactionDate: '2026-01-03', odometer: 0, litres: 0 },
    { id: 3, transactionDate: '2026-01-05', odometer: 17, litres: 10 },
    { id: 4, transactionDate: '2026-01-07', odometer: null, litres: null },
  ];
  assert.deepEqual(sortedPetrolTransactions(rows, 'odometerLowest').map(({ id }) => id), [2, 1, 3, 4]);
  assert.deepEqual(sortedPetrolTransactions(rows, 'litresLowest').map(({ id }) => id), [2, 1, 3, 4]);
  assert.deepEqual(sortedPetrolTransactions(rows, 'litres').map(({ id }) => id), [3, 1, 2, 4]);
});
