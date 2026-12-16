import assert from 'node:assert/strict';
import test from 'node:test';
import { parseCompanyLimit, petrolEmployeeContribution } from '../src/features/benefits/viewmodels/petrolCompanyLimit.ts';

test('company limit accepts zero and cents and preserves the existing contribution calculation', () => {
  assert.equal(parseCompanyLimit('0'), 0);
  assert.equal(parseCompanyLimit('1250,50'), 1250.5);
  assert.equal(parseCompanyLimit('-1'), undefined);
  assert.equal(parseCompanyLimit('1.001'), undefined);
  assert.equal(petrolEmployeeContribution(1230.50, 1000), 230.50);
  assert.equal(petrolEmployeeContribution(1230.50, 1500), 0);
});
