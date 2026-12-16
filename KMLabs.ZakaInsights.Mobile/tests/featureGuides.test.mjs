import assert from 'node:assert/strict';
import test from 'node:test';
import { featureGuides, primaryGuides, secondaryGuides } from '../src/features/about/viewmodels/featureGuides.ts';

test('each listed guide is unique, opens a real area, and has explanatory sections', () => {
  const listed = [...primaryGuides, ...secondaryGuides];
  assert.equal(new Set(listed).size, listed.length);
  assert.deepEqual([...listed].sort(), Object.keys(featureGuides).sort());
  assert.ok(listed.every((id) => featureGuides[id].sections.length > 0));
  assert.match(featureGuides.loans.sections[1][1], /aren’t available/);
});
