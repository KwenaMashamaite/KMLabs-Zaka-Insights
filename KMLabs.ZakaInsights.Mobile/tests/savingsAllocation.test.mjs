import assert from 'node:assert/strict';
import test from 'node:test';
import { projectedAllocations, manualAllocation } from '../src/features/savings/viewmodels/savingsAllocation.ts';

const goal = { allocationBudget: 90, targets: [
  { id: 2, name: 'Large', targetAmount: 100, savedAmount: 0, targetDate: '2026-06-01', createdAtUtc: '2026-01-01' },
  { id: 1, name: 'Small', targetAmount: 50, savedAmount: 10, targetDate: '2026-07-01', createdAtUtc: '2026-01-02' },
] };

test('automatic preview uses the server order and manual allocations never move money to another target', () => {
  assert.deepEqual(projectedAllocations(goal), [{ targetId: 1, amount: 40 }, { targetId: 2, amount: 50 }]);
  assert.deepEqual(manualAllocation(goal, { 1: '12.10' }, 1), { allocations: [{ targetId: 1, amount: 12.1 }], total: 12.1 });
  assert.match(manualAllocation(goal, { 1: '41' }).error, /remaining/);
  assert.match(manualAllocation(goal, { 2: '51', 1: '40' }).error, /available/);
  assert.match(manualAllocation(goal, { 2: '10' }, 1).error, /eligible/);
});
