import assert from 'node:assert/strict';
import test from 'node:test';
import { applyPreferenceDraft, preferenceValue } from '../src/features/settings/viewmodels/preferenceDraft.ts';

test('preference writes preserve unrelated freshly loaded values and nested report flags', () => {
  const fresh = { internalTransferMatchingEnabled: true, crossBankTransferMatchingEnabled: false, reportContent: { includeBudgets: true, includeBenefits: false } };
  assert.deepEqual(applyPreferenceDraft(fresh, { internalTransferMatchingEnabled: false, 'reportContent.includeBenefits': true, unsupported: true }),
    { internalTransferMatchingEnabled: false, crossBankTransferMatchingEnabled: false, reportContent: { includeBudgets: true, includeBenefits: true } });
  assert.equal(preferenceValue(fresh, 'reportContent.includeBenefits'), false);
  assert.equal(fresh.internalTransferMatchingEnabled, true);
});
