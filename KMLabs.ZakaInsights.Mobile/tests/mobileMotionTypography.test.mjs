import assert from 'node:assert/strict';
import test from 'node:test';
import { pulseCurve, pulseMotion } from '../src/shared/motion/pulseMotion.ts';
import { sheetMotion } from '../src/shared/components/sheetDismissal.ts';
import { typography } from '../src/theme/layoutTokens.ts';

test('skeleton pulse reaches both opacity limits over two equal intervals', () => {
  assert.deepEqual(pulseMotion, { minimumOpacity: 0.35, maximumOpacity: 0.8, reducedOpacity: 0.65, halfDuration: 800 });
  assert.equal(pulseCurve(0), 0);
  assert.equal(pulseCurve(0.5), 1);
  assert.equal(pulseCurve(1), 0);
  assert.ok(Math.abs(pulseCurve(0.25) - pulseCurve(0.75)) < 1e-10);
  assert.ok(pulseMotion.reducedOpacity >= pulseMotion.minimumOpacity && pulseMotion.reducedOpacity <= pulseMotion.maximumOpacity);
});

test('sheet exit and gesture thresholds match the mobile motion specification', () => {
  assert.deepEqual(sheetMotion, { dismissDistance: 110, dismissVelocity: 0.9, exitDuration: 160 });
});

test('text roles use scalable platform fonts and specified sizes and weights', () => {
  const expected = {
    caption: [12, '400'], captionPill: [12, '600'], compactLabel: [12, '700'],
    body: [14, '400', 19], bodyLarge: [15, '400', 22], input: [15, '400'], confirmation: [15, '400', 23],
    button: [15, '800'], segment: [15, '700'], segmentSelected: [15, '800'],
    tab: [17, '700'], tabSelected: [17, '800'], compactTab: [15, '700'], compactTabSelected: [15, '800'],
    contentHeading: [17, '800'], sectionTitle: [22, '800'], subtitle: [24, '700'],
    sheetTitle: [28, '800'], screenTitle: [30, '800'], display: [34, '800'],
  };
  for (const [role, [size, weight, lineHeight]] of Object.entries(expected)) {
    assert.equal(typography[role].fontSize, size, role);
    assert.equal(typography[role].fontWeight, weight, role);
    assert.equal(typography[role].lineHeight, lineHeight, role);
    assert.equal('fontFamily' in typography[role], false, role);
  }
  assert.equal(typography.sheetTitle.letterSpacing, -0.4);
  assert.equal(typography.screenTitle.letterSpacing, -0.6);
});
