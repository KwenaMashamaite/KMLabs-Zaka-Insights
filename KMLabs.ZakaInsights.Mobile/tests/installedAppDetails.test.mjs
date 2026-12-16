import assert from 'node:assert/strict';
import test from 'node:test';
import { installedAppDetails } from '../src/features/about/viewmodels/installedAppDetails.ts';

test('about uses only the installed app’s native version and build, never host or config values', () => {
  const expected = { id: 'com.example.myapp', name: 'App' };
  const installed = { applicationId: expected.id, applicationName: expected.name, nativeApplicationVersion: '1.1.0', nativeBuildVersion: '9' };
  assert.deepEqual(installedAppDetails(installed, expected), { version: '1.1.0', build: '9' });
  assert.deepEqual(installedAppDetails({ ...installed, applicationId: 'host.expo' }, expected), { version: undefined, build: undefined });
  assert.deepEqual(installedAppDetails({ ...installed, nativeBuildVersion: '' }, expected), { version: '1.1.0', build: undefined });
});
