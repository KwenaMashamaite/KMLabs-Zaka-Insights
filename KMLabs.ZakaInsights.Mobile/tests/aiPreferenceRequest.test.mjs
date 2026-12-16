import assert from 'node:assert/strict';
import test from 'node:test';
import { aiPreferenceRequest } from '../src/features/settings/viewmodels/aiPreferenceRequest.ts';

test('AI settings preserve current retention and omit the read-only storage flag', () => {
  assert.deepEqual(aiPreferenceRequest({ persistentChatHistoryEnabled: false, chatHistoryRetentionPeriod: 2,
    financialAdvisorEnabled: true, externalResearchEnabled: false }), {
    chatHistoryRetentionPeriod: 2, financialAdvisorEnabled: true, externalResearchEnabled: false,
  });
});
