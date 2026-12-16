import assert from 'node:assert/strict';
import test from 'node:test';
import { petrolUsageHistory } from '../src/features/benefits/viewmodels/petrolUsage.ts';

test('usage history reports fuel and distance separately and retains genuine zero readings', () => {
  const statements = [
    { id: 2, statementMonth: '2026-02-01', usage: null },
    { id: 3, statementMonth: '2026-03-01', usage: { litresFuelled: 44.5, kilometresCovered: 320 } },
    { id: 1, statementMonth: '2026-01-01', usage: { litresFuelled: 0 } },
  ];
  assert.deepEqual(petrolUsageHistory(statements, 'fuel').map(({ reading }) => reading), [0, 44.5]);
  assert.deepEqual(petrolUsageHistory(statements, 'distance').map(({ reading }) => reading), [320]);
});

test('all-card history keeps distinct cards with overlapping statement identities and dates', async () => {
  const { petrolUsageAcrossCards } = await import('../src/features/benefits/viewmodels/petrolUsage.ts');
  const cards = [
    { id: 4, provider: 'A', statements: [{ id: 7, statementMonth: '2026-01-01', usage: { litresFuelled: 0 } }] },
    { id: 4, provider: 'B', statements: [{ id: 7, statementMonth: '2026-01-01', usage: { litresFuelled: 30 } }] },
  ];
  const rows = petrolUsageAcrossCards(cards, 'fuel');
  assert.deepEqual(rows.map(({ reading }) => reading), [0, 30]);
  assert.equal(new Set(rows.map(({ key }) => key)).size, 2);
  assert.deepEqual(petrolUsageAcrossCards(cards, 'distance'), []);
});
