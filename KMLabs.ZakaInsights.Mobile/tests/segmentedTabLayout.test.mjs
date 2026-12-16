import assert from 'node:assert/strict';
import test from 'node:test';
import { shouldStackSegmentedTabs } from '../src/shared/components/segmentedTabLayout.ts';

test('a selector in a narrow sheet stacks even when the phone itself is wide', () => {
  assert.equal(shouldStackSegmentedTabs(450, 1, 4, true), false);
  assert.equal(shouldStackSegmentedTabs(280, 1, 4, true), true);
});

test('larger system text gets full-width tabs without changing labels or font scaling', () => {
  assert.equal(shouldStackSegmentedTabs(500, 1.25, 4, true), false);
  assert.equal(shouldStackSegmentedTabs(900, 1.4, 4, true), true);
  assert.equal(shouldStackSegmentedTabs(320, 2, 2, false), true);
});

test('compact and regular selectors account for their different width requirements', () => {
  assert.equal(shouldStackSegmentedTabs(360, 1, 4, true), false);
  assert.equal(shouldStackSegmentedTabs(360, 1, 4, false), true);
});
