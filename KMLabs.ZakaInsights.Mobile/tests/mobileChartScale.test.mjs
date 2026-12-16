import assert from 'node:assert/strict';
import test from 'node:test';
import { chartLabelIndices, chartScale, chartSlots, datePosition, safePercent } from '../src/shared/charts/chartScale.ts';
import { formatChartTick } from '../src/shared/charts/chartFormatting.ts';

test('signed scales align data and gridlines on one finite zero baseline', () => {
  const scale = chartScale([-520, 0, 320]);
  assert.ok(scale.low <= -520 && scale.high >= 320);
  assert.ok(scale.ticks.includes(0));
  assert.ok(scale.fraction(-520) > scale.fraction(0));
  assert.ok(scale.fraction(320) < scale.fraction(0));
  assert.ok(scale.ticks.every(Number.isFinite));
  const onlyNegative = chartScale([-17, -2]);
  assert.equal(onlyNegative.fraction(0), 0);
  assert.ok(onlyNegative.fraction(-17) > onlyNegative.fraction(-2));
});

test('zero, missing and invalid data keep a finite scale without generating a reading', () => {
  const scale = chartScale([null, undefined, NaN, Infinity, 0]);
  assert.deepEqual(scale.ticks, chartScale([0]).ticks);
  assert.ok(scale.high > scale.low);
  assert.ok(Number.isFinite(scale.fraction(0)));
});

test('percentage and transaction-count scales use meaningful units', () => {
  assert.deepEqual(chartScale([2], { integer: true }).ticks, [2, 1, 0]);
  const percent = chartScale([35, 115], { maximum: 100 });
  assert.ok(percent.high >= 115);
  assert.ok(percent.ticks.includes(100));
  assert.equal(safePercent(125), 100);
  assert.equal(safePercent(-5), 0);
});

test('long intervals retain missing positions and disconnect sparse lines', () => {
  const positions = ['2025-12', '2026-01', '2026-03'].map((month) => datePosition(month, 'month'));
  assert.deepEqual(chartSlots(positions), [{ index: 0, connect: false }, { index: 1, connect: true }, { index: 3, connect: false }]);
  assert.equal(datePosition('2025-02-30', 'day'), undefined);
  assert.equal(datePosition('2024-02-29', 'day') + 1, datePosition('2024-03-01', 'day'));
  assert.notEqual(datePosition('2026-03-02', 'day'), datePosition('2026-04-01', 'day'));
});

test('duplicate date or categorical points retain their order and are not discarded', () => {
  assert.deepEqual(chartSlots([2025, 2025, 2026]).map((row) => row.index), [0, 1, 2]);
  assert.deepEqual(chartSlots([undefined, undefined]).map((row) => row.index), [0, 1]);
});

test('readable date ticks retain endpoints and intermediate observations where space allows', () => {
  assert.deepEqual(chartLabelIndices(0, 5), []);
  assert.deepEqual(chartLabelIndices(1, 2), [0]);
  assert.deepEqual(chartLabelIndices(12, 5), [0, 3, 6, 8, 11]);
  assert.deepEqual(chartLabelIndices(9, 2), [0, 8]);
});

test('axis labels can be abbreviated without losing the underlying signed values', () => {
  const amount = (value) => 'R' + value.toFixed(2);
  assert.equal(formatChartTick(-80, amount), 'R-80.00');
  assert.match(formatChartTick(-1_500_000, amount), /^[-−]1[.,]5m$/);
  assert.equal(amount(-1_500_000), 'R-1500000.00');
});
