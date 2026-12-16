import assert from 'node:assert/strict';
import test from 'node:test';
import { searchIndividualSettings } from '../src/features/settings/viewmodels/settingsSearch.ts';

test('individual settings route to their actual editor and obey optional feature gates', () => {
  const features = new Set();
  const find = (title) => searchIndividualSettings(title, features)[0]?.destination;
  assert.deepEqual(find('interim reports'), { type: 'editor', id: 'reportGeneration' });
  assert.deepEqual(find('savings account health'), { type: 'editor', id: 'reportGeneration' });
  assert.deepEqual(find('income breakdown'), { type: 'editor', id: 'reportSections' });
  assert.equal(find('AI insights'), undefined);
  features.add('AdvancedBudgetReports');
  assert.deepEqual(find('AI insights'), { type: 'editor', id: 'reportSections' });
  assert.deepEqual(find('PDF protection'), { type: 'section', id: 'security' });
  assert.deepEqual(searchIndividualSettings('  ', features), []);
});
