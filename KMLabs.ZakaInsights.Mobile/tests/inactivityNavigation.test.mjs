import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import './support/typescript.mjs';

const { InactivityNavigation } = await import('../src/application/navigation/InactivityNavigation.ts');
const { SessionRenewal } = await import('../src/features/auth/services/SessionRenewal.ts');

const signedIn = {
  index: 0,
  routes: [{ name: 'Main', state: {
    index: 1,
    routes: [{ name: 'Home' }, { name: 'Budgets', state: {
      index: 1,
      routes: [{ name: 'Overview' }, { name: 'BudgetItemDetail', params: { itemId: 42 } }],
    } }],
  } }],
};

test('inactivity captures the current nested destination and its Back path before authentication is removed', () => {
  const navigation = new InactivityNavigation();
  let now = Date.parse('2026-12-18T00:00:00Z');
  const profile = { id: 'owner', name: 'A', surname: 'B', email: 'owner@example.invalid', emailVerified: true };
  const session = { profile, accessToken: 'bearer', expiresAt: new Date(now + 120_000).toISOString(), lastInteractionAt: now };
  const renewal = new SessionRenewal({
    refresh: async () => { throw new Error('Unexpected refresh'); },
    save: async () => {},
    now: () => now,
    onExpired: (reason, active) => navigation.capture(reason, active.profile.id, signedIn),
  });
  renewal.setInactivityTimeout(30);
  renewal.replace(session);

  now += 30_000;
  assert.equal(renewal.enforceDeadline(), 'inactivity');
  assert.equal(renewal.current(), null);
  assert.equal(navigation.forAccount(undefined), undefined);
  const restored = navigation.forAccount(profile.id);
  assert.deepEqual(restored, signedIn);
  const budgetStack = restored.routes[0].state.routes[1].state;
  assert.equal(budgetStack.routes[budgetStack.index].params.itemId, 42);
  assert.equal(budgetStack.routes[budgetStack.index - 1].name, 'Overview');
  navigation.clear();
  assert.equal(navigation.forAccount(profile.id), undefined);
});

test('another account and non-inactivity sign-outs cannot restore protected navigation', () => {
  const navigation = new InactivityNavigation();
  assert.equal(navigation.forAccount('owner'), undefined);
  navigation.capture('inactivity', 'owner', signedIn);
  assert.equal(navigation.forAccount('other'), undefined);
  navigation.clear(); // The newly authenticated navigator has mounted.
  assert.equal(navigation.forAccount('owner'), undefined);
  navigation.capture('inactivity', 'owner', signedIn);
  navigation.capture('sessionEnded', 'owner', signedIn);
  assert.equal(navigation.forAccount('owner'), undefined);
});

test('a timeout without a mounted protected destination falls back to Home', () => {
  const navigation = new InactivityNavigation();
  navigation.capture('inactivity', 'owner', { index: 0, routes: [{ name: 'Auth' }] });
  assert.equal(navigation.forAccount('owner'), undefined);
  navigation.capture('inactivity', 'owner', undefined);
  assert.equal(navigation.forAccount('owner'), undefined);
});

test('the root navigator restores only at the authenticated mount and consumes the destination when ready', async () => {
  const root = await readFile(new URL('../src/application/navigation/RootNavigator.tsx', import.meta.url), 'utf8');
  const auth = await readFile(new URL('../src/features/auth/viewmodels/useAuthSessionViewModel.ts', import.meta.url), 'utf8');
  assert.match(root, /useAuthSessionViewModel\(captureOnSessionEnd\)/);
  assert.match(root, /accountId = authSessionViewModel\.session\?\.profile\.id/);
  assert.match(root, /<NavigationContainer\s+key=\{authSessionViewModel\.isAuthenticated/);
  assert.match(root, /initialState=\{inactivityNavigation\.forAccount\(accountId\)\}/);
  assert.match(root, /onReady=\{\(\) => \{ if \(accountId !== undefined\) inactivityNavigation\.clear\(\)/);
  assert.match(auth, /onExpired: \(reason, active, pendingRotation\) => \{\s*onSessionEnded\(reason, active\.profile\.id\);/);
});
