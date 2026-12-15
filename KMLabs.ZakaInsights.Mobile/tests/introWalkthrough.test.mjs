import assert from 'node:assert/strict';
import test from 'node:test';
import { getIntroPageControls, introExamples, introPageAtOffset, introSlides } from '../src/features/auth/models/introSlides.ts';
import { completeIntro, resolveIntroRoute } from '../src/features/auth/services/introPreference.ts';
import { resolveAuthStartup } from '../src/features/auth/services/resolveAuthStartup.ts';
import { completeSignOut } from '../src/features/auth/services/authCleanup.ts';

test('the walkthrough contains the three ordered slides and clamps swipe positions', () => {
  assert.deepEqual(introSlides.map((slide) => slide.id), ['transactions', 'budgets', 'insights']);
  assert.deepEqual([-50, 0, 149, 150, 300, 600, 950].map((offset) => introPageAtOffset(offset, 300)), [0, 0, 0, 1, 1, 2, 2]);
  assert.equal(introPageAtOffset(20, 0), 0);
  assert.equal(introPageAtOffset(NaN, 300), 0);
});

test('the three slides contain the approved illustrative content', () => {
  assert.deepEqual(introExamples.transactions, {
    title: 'Bank statement', caption: 'Imported transactions', category: 'Groceries', amount: '−R 842.60',
  });
  assert.deepEqual(introExamples.budgets, {
    title: 'December budget', remaining: 'R 4,850 left', category: 'Groceries', spent: 'R 2,408 spent',
  });
  assert.equal(introExamples.insights.title, 'December cash flow');
  assert.equal(introExamples.insights.caption, 'Illustrative monthly overview');
  assert.equal(introExamples.insights.bars.length, 4);
});

test('arrows stay within the carousel and only the last slide offers Get started', () => {
  assert.deepEqual(introSlides.map((_, page) => getIntroPageControls(page)), [
    { previous: null, next: 1, showGetStarted: false },
    { previous: 0, next: 2, showGetStarted: false },
    { previous: 1, next: null, showGetStarted: true },
  ]);
});

test('an unseen signed-out installation opens the intro with its original destination', async () => {
  for (const destination of ['Welcome', 'Login']) {
    assert.deepEqual(await resolveIntroRoute(destination, false, async () => false), {
      name: 'Intro', params: { destination },
    });
    assert.deepEqual(await resolveIntroRoute(destination, false, async () => true), { name: destination });
  }
});

test('biometric fallback bypasses the intro without reading its preference', async () => {
  let reads = 0;
  const route = await resolveIntroRoute('Login', true, async () => { reads += 1; return false; });
  assert.deepEqual(route, { name: 'Login' });
  assert.equal(reads, 0);
});

test('restored sessions and biometric prompts take precedence over signed-out routing', async () => {
  for (const [enabled, restored, expected] of [[false, true, 'restored'], [true, true, 'biometric'], [true, false, 'biometric']]) {
    const calls = [];
    const decision = await resolveAuthStartup({
      isBiometricEnabled: async () => enabled,
      getAvailability: async () => ({ isAvailable: true }),
      restoreSession: async () => { calls.push('restore'); return restored; },
      hasAccountData: async () => false,
    });
    assert.equal(decision, expected);
    assert.deepEqual(calls, enabled ? [] : ['restore']);
  }
});

for (const destination of ['Welcome', 'Login']) {
  test('Get started persists the installation flag before navigating to ' + destination, async () => {
    let seen = false;
    const next = await completeIntro(async () => { seen = true; }, destination);
    assert.equal(seen, true);
    assert.equal(next, destination);
    assert.deepEqual(await resolveIntroRoute(destination, false, async () => seen), { name: destination });
  });
}

test('a failed save does not return a destination and can be retried', async () => {
  let seen = false;
  await assert.rejects(completeIntro(async () => { throw new Error('storage'); }, 'Welcome'), /storage/);
  assert.equal(seen, false);
  assert.equal(await completeIntro(async () => { seen = true; }, 'Welcome'), 'Welcome');
  assert.equal(seen, true);
});

test('sign-out and a new launch leave the separate intro preference intact', async () => {
  let seen = false;
  await completeIntro(async () => { seen = true; }, 'Welcome');
  const events = [];
  await completeSignOut(
    async () => { events.push('session'); },
    async () => { events.push('biometrics'); },
    () => { events.push('signed-out'); },
  );
  assert.deepEqual(events, ['session', 'biometrics', 'signed-out']);
  assert.deepEqual(await resolveIntroRoute('Welcome', false, async () => seen), { name: 'Welcome' });
});

test('a preference read failure propagates instead of silently replaying the intro', async () => {
  await assert.rejects(resolveIntroRoute('Welcome', false, async () => { throw new Error('storage'); }), /storage/);
});
