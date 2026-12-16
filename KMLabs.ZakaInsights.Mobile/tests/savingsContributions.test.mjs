import assert from 'node:assert/strict';
import test from 'node:test';
import { contributionDates, contributionHistory, validContributionRange } from '../src/features/savings/viewmodels/savingsContributions.ts';

test('contribution presets start on the first of a local calendar month and custom days are valid and inclusive', () => {
  const today = new Date(2026, 11, 16, 1);
  assert.deepEqual(contributionDates('3months', {}, today), { from: '2026-10-01', to: '2026-12-16' });
  assert.deepEqual(contributionDates('all', {}, today), { from: '', to: '2026-12-16' });
  assert.equal(validContributionRange('2026-02-29', '2026-12-01'), false);
  assert.equal(validContributionRange('2026-12-02', '2026-12-01'), false);
  assert.equal(validContributionRange('2026-10-01', '2026-10-01'), true);
});

test('history uses calendar days, preserves cents and refuses ambiguous account matches', () => {
  const a = { provider: 'A', accountNumber: '1234', accountName: 'Trip', displayName: 'Trip' };
  const b = { ...a, provider: 'B', accountName: 'Emergency', displayName: 'Emergency' };
  const first = { accountNumber: '1234', accountName: 'Trip', date: '2026-10-01T00:00:00+02:00', amount: 10.10 };
  const second = { ...first, date: '2026-10-31', amount: 0.20 };
  const bounds = { from: '2026-10-01', to: '2026-10-31' };
  const all = [first, second, { ...first, accountName: 'Unknown' }, { ...first, date: '2026-11-01' }];
  assert.deepEqual(contributionHistory(all, [a, b], a, bounds),
    { rows: [second, first], total: 10.30, months: [{ month: '2026-10', amount: 10.30 }] });
  assert.deepEqual(contributionHistory(all, [a, { ...a, provider: 'C' }], a, bounds).rows, []);
});

test('chart preserves empty calendar months without adding history rows or changing totals', () => {
  const rows = [{ date: '2026-01-12', amount: 1.25 }, { date: '2026-03-19', amount: 10.5 }];
  const all = contributionHistory(rows, [], null, { from: '', to: '2026-04-06' });
  assert.deepEqual(all.months, [
    { month: '2026-01', amount: 1.25 }, { month: '2026-02', amount: 0 },
    { month: '2026-03', amount: 10.5 }, { month: '2026-04', amount: 0 },
  ]);
  assert.equal(all.rows.length, 2);
  assert.equal(all.total, 11.75);
  assert.deepEqual(contributionHistory(rows, [], null, { from: '2026-02-01', to: '2026-02-28' }).months, []);
  assert.deepEqual(contributionHistory(rows, [], null, { from: '2026-01-15', to: '2026-03-19' }).months,
    [{ month: '2026-01', amount: 0 }, { month: '2026-02', amount: 0 }, { month: '2026-03', amount: 10.5 }]);
});
