import assert from 'node:assert/strict';
import test from 'node:test';
import { settingsPanelFor, settingsPanels } from '../src/features/settings/viewmodels/settingsPanels.ts';
import { searchIndividualSettings } from '../src/features/settings/viewmodels/settingsSearch.ts';

test('search opens the inline panel that owns the individual setting', () => {
  const cases = [
    ['automatic sign out', 'general', 'session'], ['chat tool permissions', 'ai', 'permissions'],
    ['show assistant activity', 'ai', 'aiFeatures'], ['after voice input', 'ai', 'chatDictation'], ['included report sections', 'reports', 'reportSections'],
    ['personal access tokens', 'access', 'access'], ['document password', 'security', 'security'],
  ];
  for (const [query, panel, child] of cases) {
    const found = searchIndividualSettings(query, new Set())[0];
    assert.ok(found, query);
    assert.deepEqual(settingsPanelFor(found.destination), { panel, child });
    assert.ok(settingsPanels[panel].options.some(({ value }) => value === child), query);
  }
});

test('unavailable optional functionality stays out of results', () => {
  assert.deepEqual(searchIndividualSettings('financial chat history retention', new Set()), []);
  const [result] = searchIndividualSettings('financial chat history retention', new Set(['PersistentChatHistory']));
  assert.deepEqual(settingsPanelFor(result.destination), { panel: 'ai', child: 'history' });
});
