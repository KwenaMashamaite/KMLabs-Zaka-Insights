import assert from 'node:assert/strict';
import test from 'node:test';
import { readThemePreference, resolveThemePreference } from '../src/theme/themePreference.ts';

test('system follows the latest device setting and manual themes override it', () => {
  assert.equal(readThemePreference(null), 'system');
  assert.equal(readThemePreference('invalid'), 'system');
  assert.equal(readThemePreference('dark'), 'dark');
  assert.equal(resolveThemePreference('system', 'light'), 'light');
  assert.equal(resolveThemePreference('system', 'dark'), 'dark');
  assert.equal(resolveThemePreference('dark', 'light'), 'dark');
  assert.equal(resolveThemePreference('light', 'dark'), 'light');
});
