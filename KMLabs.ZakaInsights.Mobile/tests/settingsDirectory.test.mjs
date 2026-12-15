import assert from 'node:assert/strict';
import test from 'node:test';
import { settingsDirectory } from '../src/features/settings/viewmodels/settingsDirectory.ts';

test('search preserves matching sections and only shows matching options within those sections', () => {
  const empty = new Set();
  assert.deepEqual(settingsDirectory('  cross-bank  ', empty).map(({ id, options }) => [id, options.map(({ label }) => label)]),
    [['financial', ['Cross-bank transfer matching']]]);
  assert.deepEqual(settingsDirectory('not-a-setting', empty), []);
  assert.equal(settingsDirectory('“', empty).length, 0);
  assert.ok(settingsDirectory('', empty).some(({ id }) => id === 'appearance'));
});

test('search excludes conditional report and chat options unless their actual capability is enabled', () => {
  assert.deepEqual(settingsDirectory('advanced budget', new Set()), []);
  assert.deepEqual(settingsDirectory('history retention', new Set()), []);
  assert.equal(settingsDirectory('advanced budget', new Set(['AdvancedBudgetReports']))[0].id, 'reports');
  assert.equal(settingsDirectory('history retention', new Set(['PersistentChatHistory']))[0].id, 'ai');
});
