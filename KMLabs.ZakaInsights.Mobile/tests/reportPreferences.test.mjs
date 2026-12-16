import assert from 'node:assert/strict';
import test from 'node:test';
import { reportGenerationPreferences, reportSectionPreferences } from '../src/features/settings/viewmodels/reportPreferences.ts';

test('report preferences do not let users disable budgets or toggle unavailable AI insights', () => {
  assert.equal(reportGenerationPreferences.path, 'financial');
  const field = (key, enabled) => reportSectionPreferences(enabled).fields.find((item) => item.key === key);
  assert.equal(field('reportContent.includeBudgets', true).readOnly, true);
  assert.equal(field('reportContent.includeAiInsights', false).readOnly, true);
  assert.equal(field('reportContent.includeAiInsights', true).readOnly, false);
  assert.deepEqual(reportGenerationPreferences.fields.find(({ key }) => key === 'spendingAnalysisPeriod').choices.map(({ value }) => value), [0, 1, 2]);
});
