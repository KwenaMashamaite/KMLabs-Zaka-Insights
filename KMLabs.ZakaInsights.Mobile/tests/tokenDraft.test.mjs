import assert from 'node:assert/strict';
import test from 'node:test';
import { buildTokenRequest } from '../src/features/settings/viewmodels/tokenDraft.ts';

test('creation validates a name and scope and sends explicit permissions and UTC expiry', () => {
  assert.equal(buildTokenRequest('a', new Set(['canReadBudgets']), 30), null);
  assert.equal(buildTokenRequest('reporting', new Set(), 30), null);
  const built = buildTokenRequest(' reporting ', new Set(['canReadBudgets']), 30, Date.UTC(2025, 0, 1));
  assert.equal(built.name, 'reporting');
  assert.equal(built.canReadBudgets, true);
  assert.equal(built.canWriteBudgets, false);
  assert.equal(built.expiresAt, '2025-01-31T00:00:00.000Z');
  assert.equal(buildTokenRequest('reporting', new Set(['canReadBudgets']), null).expiresAt, null);
});
