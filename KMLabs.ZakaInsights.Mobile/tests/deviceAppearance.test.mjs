import test from 'node:test';
import assert from 'node:assert/strict';
import { createDeviceAppearanceStore } from '../src/theme/deviceAppearanceStore.ts';
import { resolveThemePreference } from '../src/theme/themePreference.ts';

test('System reflects both directions, including a native change missing from the JS cache', () => {
  let cached = 'light';
  let native = 'light';
  const events = new Map();
  const listen = (name, notify) => {
    events.set(name, notify);
    return { remove: () => events.delete(name) };
  };
  const store = createDeviceAppearanceStore({
    readCached: () => cached,
    readCurrent: () => native,
    onAppearanceChange: (notify) => listen('appearance', notify),
    onForeground: (notify) => listen('foreground', notify),
    onWindowFocus: (notify) => listen('focus', notify),
  });
  const seen = [store.getSnapshot()];
  const remove = store.subscribe(() => seen.push(store.getSnapshot()));

  cached = native = 'dark';
  events.get('appearance')();
  native = 'light'; // Native changed, but JS still reports dark.
  events.get('focus')();
  native = 'dark';
  events.get('foreground')();
  native = 'light';
  events.get('foreground')();

  assert.deepEqual(seen, ['light', 'dark', 'light', 'dark', 'light']);
  assert.deepEqual(seen.map((value) => resolveThemePreference('light', value)), Array(5).fill('light'));
  assert.deepEqual(seen.map((value) => resolveThemePreference('dark', value)), Array(5).fill('dark'));
  remove();
  assert.equal(events.size, 0);
});

test('uses standard Appearance on platforms without a direct native snapshot', () => {
  let cached = null;
  const store = createDeviceAppearanceStore({
    readCached: () => cached,
    onAppearanceChange: () => ({ remove() {} }),
  });
  assert.equal(store.getSnapshot(), null);
  cached = 'light';
  assert.equal(store.getSnapshot(), 'light');
  cached = 'dark';
  assert.equal(store.getSnapshot(), 'dark');
});
