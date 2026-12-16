import test from 'node:test';
import assert from 'node:assert/strict';
import { shouldShowResumeFailure } from '../src/application/navigation/resumeFailurePresentation.ts';

test('only one active shared session incident is presented until dismissed', () => {
  const incident = { kind: 'timeout' };
  assert.equal(shouldShowResumeFailure(incident, undefined, false), true);
  assert.equal(shouldShowResumeFailure(incident, incident, false), false);
  assert.equal(shouldShowResumeFailure({ kind: 'timeout' }, incident, false), true);
});

test('background retry suppresses both old and new failures until it finishes', () => {
  const failed = { kind: 'network' };
  const retryFailure = { kind: 'offline' };
  assert.equal(shouldShowResumeFailure(failed, failed, true), false);
  assert.equal(shouldShowResumeFailure(retryFailure, failed, true), false);
  assert.equal(shouldShowResumeFailure(retryFailure, failed, false), true);
  assert.equal(shouldShowResumeFailure(undefined, failed, false), false);
});

test('cancelled and expired sessions stay outside recoverable feedback', () => {
  assert.equal(shouldShowResumeFailure({ kind: 'cancelled' }, undefined, false), false);
  assert.equal(shouldShowResumeFailure({ kind: 'sessionExpired' }, undefined, false), false);
});
