import assert from 'node:assert/strict';
import test from 'node:test';
import { suppliedTransactionLabels, transactionLabelFailure, validateTransactionLabel } from '../src/features/transactions/viewmodels/transactionLabelRules.ts';

test('provider labels are deduplicated while custom labels remain separate', () => {
  const options = [{ provider: 'A', transactionTypes: ['Fuel', 'Custom'] }, { provider: 'B', transactionTypes: ['fuel', 'Food'] }];
  const labels = suppliedTransactionLabels(options, [{ id: 1, name: 'Custom' }]);
  assert.deepEqual(labels.map(({ name, providers }) => [name, [...providers]]), [['Food', ['B']], ['Fuel', ['A', 'B']]]);
});
test('custom label names are trimmed and unique while renaming can retain the current name', () => {
  const custom = [{ id: 1, name: 'Local' }];
  assert.ok(validateTransactionLabel('   ', custom, []));
  assert.ok(validateTransactionLabel(' local ', custom, []));
  assert.ok(validateTransactionLabel('fuel', custom, ['Fuel']));
  assert.equal(validateTransactionLabel('Local', custom, [], 1), undefined);
  assert.equal(transactionLabelFailure(new Error('This category is in use.'), 'delete'), 'This category is in use and can’t be deleted.');
});
