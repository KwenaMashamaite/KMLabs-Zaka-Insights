import assert from 'node:assert/strict';
import test from 'node:test';
import { chatContextPreferences } from '../src/features/settings/viewmodels/chatContextPreferences.ts';

test('chat context displays server strategy choices and effective fallback when policy locks a selection', () => {
  const values = {
    enabled: false, selectedStrategyKey: 'sliding-window', effectiveStrategyKey: 'off',
    availableStrategies: [{ key: 'off', label: 'Off' }, null, { key: 42, label: 'Invalid' }],
  };
  assert.deepEqual(chatContextPreferences.resolveFields(values)[0].choices, [{ value: 'off', label: 'Off' }]);
  assert.equal(chatContextPreferences.stateNotice(values), 'Effective strategy: Off');
  assert.match(chatContextPreferences.locked(values), /unavailable/);
});

test('saving chat context changes only the context key, not chat retention or guidance', () => {
  assert.deepEqual(chatContextPreferences.toRequest({
    selectedStrategyKey: 'sliding-window', chatHistoryRetentionPeriod: 24, financialAdvisorEnabled: true,
  }), { strategyKey: 'sliding-window' });
});
