import assert from 'node:assert/strict';
import test from 'node:test';
import { creditMonthlyPoints, creditPreset, validCreditRange } from '../src/features/accounts/viewmodels/creditPeriods.ts';

test('portfolio credit uses the latest server point in each month without averaging', () => {
  const today = new Date(2026, 3, 10);
  assert.deepEqual(creditPreset(3, today), { from: '2026-02-01', to: '2026-04-10' });
  assert.equal(validCreditRange({ from: '2026-04-04', to: '2026-04-02' }, today), false);
  const points = [{ date: '2026-02-27', utilizedAmount: 240 }, { date: '2026-02-15', utilizedAmount: 400 },
    { date: '2026-04-02', utilizedAmount: 70 }, { date: '2026-01-24', utilizedAmount: 500 }];
  assert.deepEqual(creditMonthlyPoints({ points }, creditPreset(3, today)).points, [points[0], points[2]]);
});

test('peak is the highest visible ratio, not the highest rand balance', async () => {
  const { peakCreditPeriod } = await import('../src/features/accounts/viewmodels/creditPeriods.ts');
  assert.equal(peakCreditPeriod({ points: [{ utilizedAmount: 80, creditLimit: 100 }, { utilizedAmount: 200, creditLimit: 500 }] }), 80);
  assert.equal(peakCreditPeriod({ points: [{ utilizedAmount: 10, creditLimit: 0 }] }), undefined);
});
