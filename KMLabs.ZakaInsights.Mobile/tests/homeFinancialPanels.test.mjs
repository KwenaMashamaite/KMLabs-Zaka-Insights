import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { homeEmptyPanels } from '../src/features/home/presentation/homeEmptyPanels.ts';

const themeSource = await readFile(new URL('../src/theme/appTheme.ts', import.meta.url), 'utf8');
const themeModule = ts.transpileModule(themeSource, {
  compilerOptions: { module: ts.ModuleKind.ESNext },
}).outputText;
const { getAppColors } = await import('data:text/javascript;base64,' + Buffer.from(themeModule).toString('base64'));

function luminance(color) {
  const rgb = color.startsWith('#')
    ? color.slice(1).match(/../g).map((value) => parseInt(value, 16))
    : (() => {
      const [r, g, b, alpha] = color.match(/\d+(?:\.\d+)?/g).map(Number);
      // White is the brightest possible pixel behind the dark content fills.
      return [r, g, b].map((value) => value * alpha + 255 * (1 - alpha));
    })();
  const channels = rgb.map((value) => {
    const channel = value / 255;
    return channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4;
  });
  return channels[0] * 0.2126 + channels[1] * 0.7152 + channels[2] * 0.0722;
}

function contrast(first, second) {
  const values = [luminance(first), luminance(second)].sort((a, b) => b - a);
  return (values[0] + 0.05) / (values[1] + 0.05);
}

test('fresh Home panels explain missing data without fabricated values or actions', () => {
  assert.deepEqual(Object.keys(homeEmptyPanels), ['balance', 'cashFlow', 'recentActivity']);
  assert.deepEqual(Object.values(homeEmptyPanels).map(({ title }) => title), [
    'No balance yet', 'No cash flow data yet', 'No recent transactions',
  ]);
  for (const panel of Object.values(homeEmptyPanels)) {
    assert.deepEqual(Object.keys(panel), ['label', 'title', 'description', 'icon']);
    assert.doesNotMatch(panel.title + panel.description, /\d|\bR\s*0|[$€£]/);
    assert.ok(panel.description.length > 15);
  }
  assert.match(homeEmptyPanels.balance.description, /import.*statement/i);
  assert.match(homeEmptyPanels.cashFlow.description, /money in and out/i);
  assert.match(homeEmptyPanels.recentActivity.description, /imported transactions/i);
});

for (const mode of ['light', 'dark']) {
  test(mode + ' Home panel text meets normal-text contrast on its actual surfaces', () => {
    const colors = getAppColors(mode);
    assert.ok(contrast(colors.text, colors.surface) >= 4.5);
    assert.ok(contrast(colors.muted, colors.surface) >= 4.5);
    assert.ok(contrast(colors.text, colors.surfaceRaised) >= 4.5);
    assert.ok(contrast(colors.muted, colors.surfaceRaised) >= 4.5);
    assert.ok(contrast(colors.informationText, colors.informationSurface) >= 4.5);
  });
}
