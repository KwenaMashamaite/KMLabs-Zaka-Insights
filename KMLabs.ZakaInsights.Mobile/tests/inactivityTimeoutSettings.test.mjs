import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import {
  defaultInactivityTimeout, inactivityTimeoutLabel, inactivityTimeoutOptions, parseInactivityTimeout,
} from '../src/features/settings/viewmodels/inactivityTimeout.ts';
import { settingsDirectory } from '../src/features/settings/viewmodels/settingsDirectory.ts';
import { searchIndividualSettings } from '../src/features/settings/viewmodels/settingsSearch.ts';

test('the Mobile inactivity choices include seven and ten minutes and default to two', () => {
  assert.equal(defaultInactivityTimeout, 120);
  assert.deepEqual(inactivityTimeoutOptions.map(({ seconds }) => seconds), [30, 60, 120, 300, 420, 600]);
  for (const { seconds, label } of inactivityTimeoutOptions) {
    assert.equal(parseInactivityTimeout(String(seconds)), seconds);
    assert.equal(inactivityTimeoutLabel(seconds), label);
  }
  for (const corrupt of [null, '', '999', 'NaN', '1.2e2', '120 ']) {
    assert.equal(parseInactivityTimeout(corrupt), 120);
  }
});

test('App timeout is a discoverable local Settings section even when optional backend features are absent', async () => {
  const emptyFeatures = new Set();
  assert.deepEqual(settingsDirectory('inactivity', emptyFeatures).map(({ id }) => id), ['session']);
  assert.deepEqual(searchIndividualSettings('automatic sign out', emptyFeatures)[0]?.destination, { type: 'section', id: 'session' });
  const navigator = await readFile(new URL('../src/features/settings/presentation/SettingsWorkspace.tsx', import.meta.url), 'utf8');
  const setting = await readFile(new URL('../src/features/settings/presentation/AppTimeoutSettings.tsx', import.meta.url), 'utf8');
  const app = await readFile(new URL('../App.tsx', import.meta.url), 'utf8');
  assert.match(setting, /Your session renews while you use the app/);
  assert.match(navigator, /child === 'session' \? <AppTimeoutSettings/);
  assert.match(app, /<InactivityTimeoutProvider><RootNavigator \/><\/InactivityTimeoutProvider>/);
});
