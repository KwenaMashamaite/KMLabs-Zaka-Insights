import assert from 'node:assert/strict';
import test from 'node:test';
import { financialChatProductName, readFinancialChatIdentity } from '../src/features/chat/models/financialChatIdentity.ts';

test('Financial Chat uses the name returned by its identity contract', () => {
  assert.equal(readFinancialChatIdentity({ displayName: '  Test Assistant  ' }), 'Test Assistant');
});

test('Financial Chat keeps product branding when there is no valid identity', () => {
  assert.equal(financialChatProductName, 'ZakaInsights');
  for (const value of [undefined, null, {}, { displayName: '' }, { displayName: '  ' },
    { displayName: 'two\nlines' }, { displayName: 'x'.repeat(81) }, { displayName: true }]) {
    assert.equal(readFinancialChatIdentity(value), financialChatProductName);
  }
});
