import assert from 'node:assert/strict';
import test from 'node:test';
import { creditHealthBand, visibleCardSuffix, readLoanCreditOverview } from '../src/features/loans/viewmodels/loanCreditHealth.ts';

test('credit health boundaries and masked display follow the existing portfolio contract', () => {
  assert.deepEqual([29.999, 30, 50, 50.001].map(creditHealthBand), ['Healthy', 'Moderate', 'Moderate', 'High']);
  assert.equal(visibleCardSuffix('masked 7920'), '•••• 7920');
  assert.equal(visibleCardSuffix('unavailable'), '••••');
  const overview = { combinedCreditLimit: 100, totalOwed: 120, availableCredit: -20, overallUtilizationPercent: 120, creditCards: [] };
  assert.deepEqual(readLoanCreditOverview(overview), overview);
  assert.throws(() => readLoanCreditOverview({ ...overview, creditCards: null }));
});
