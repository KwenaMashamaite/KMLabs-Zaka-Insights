import assert from 'node:assert/strict';
import test from 'node:test';
import { getSheetDismissal, shouldStartSheetDrag } from '../src/shared/components/sheetDismissal.ts';

test('header drag begins only for a deliberate downward gesture', () => {
  assert.equal(shouldStartSheetDrag(0, 8, true), false);
  assert.equal(shouldStartSheetDrag(2, 12, true), true);
  assert.equal(shouldStartSheetDrag(20, 12, true), false);
  assert.equal(shouldStartSheetDrag(0, -30, true), false);
  assert.equal(shouldStartSheetDrag(0, 30, false), false);
});

test('dismissal accepts a long drag or a short downward fling', () => {
  assert.equal(getSheetDismissal('drag', true, false, { dx: 0, dy: 110, vy: 0 }), 'none');
  assert.equal(getSheetDismissal('drag', true, false, { dx: 0, dy: 111, vy: 0 }), 'close');
  assert.equal(getSheetDismissal('drag', true, false, { dx: 2, dy: 20, vy: 0.9 }), 'none');
  assert.equal(getSheetDismissal('drag', true, false, { dx: 2, dy: 20, vy: 0.91 }), 'close');
  assert.equal(getSheetDismissal('drag', true, false, { dx: 0, dy: 0, vy: 2 }), 'none');
  assert.equal(getSheetDismissal('drag', true, false, { dx: 0, dy: 40, vy: 0.2 }), 'none');
});

test('dismissal rejects upward, horizontal and missing drags', () => {
  assert.equal(getSheetDismissal('drag', true, false, { dx: 0, dy: -100, vy: -2 }), 'none');
  assert.equal(getSheetDismissal('drag', true, false, { dx: 120, dy: 80, vy: 2 }), 'none');
  assert.equal(getSheetDismissal('drag', true, false), 'none');
});

test('every dismissal source is blocked while the sheet is unsafe to close', () => {
  for (const source of ['close', 'back', 'backdrop', 'drag']) {
    assert.equal(getSheetDismissal(source, false, true, { dx: 0, dy: 150, vy: 2 }), 'none');
  }
});

test('Android Back hides the keyboard first and then closes the sheet', () => {
  assert.equal(getSheetDismissal('back', true, true), 'hide-keyboard');
  assert.equal(getSheetDismissal('back', true, false), 'close');
  assert.equal(getSheetDismissal('close', true, true), 'close');
  assert.equal(getSheetDismissal('backdrop', true, false), 'close');
});
