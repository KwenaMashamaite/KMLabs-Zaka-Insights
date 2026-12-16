import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { getAppColors } from '../src/theme/appTheme.ts';

const source = (path) => readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');
const parseHex = (hex) => hex.slice(1).match(/../g).map((channel) => parseInt(channel, 16));
const parseRgba = (value) => value.match(/\d+(?:\.\d+)?/g).map(Number);
test('dark cards use the canonical 82 percent opacity with ZakaInsights colours', () => {
  const dark = getAppColors('dark');
  assert.deepEqual(parseRgba(dark.surface), [...parseHex(dark.solidSurface), 0.82]);
  assert.deepEqual(parseRgba(dark.surfaceRaised), [...parseHex(dark.solidSurfaceRaised), 0.86]);
  assert.equal(dark.background, '#090909');
  assert.equal(dark.tabSelectedIcon, '#e0c6a9');
});

test('light mode and navigation, sheets and selected fills stay solid', () => {
  const light = getAppColors('light');
  assert.equal(light.surface, light.solidSurface);
  assert.equal(light.surfaceRaised, light.solidSurfaceRaised);
  assert.match(source('theme/AppThemeProvider.tsx'), /cardSurface: colors\.surface,/);
  assert.match(source('theme/AppThemeProvider.tsx'), /sheetSurface: colors\.solidSurface,/);
  assert.match(source('theme/AppThemeProvider.tsx'), /selectedSurface: colors\.solidSurfaceRaised,/);
  assert.match(source('application/navigation/MainTabBar.tsx'), /backgroundColor: colors\.solidSurface[^\n]+\n\s*<AppTabBar/);
  assert.match(source('application/navigation/RootNavigator.tsx'), /card: colors\.solidSurface,/);
});
