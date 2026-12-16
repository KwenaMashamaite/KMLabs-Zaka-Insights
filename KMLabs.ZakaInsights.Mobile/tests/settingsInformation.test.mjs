import assert from 'node:assert/strict';
import test from 'node:test';
import { fieldHelp, settingHelp, settingsHelp } from '../src/features/settings/presentation/SettingsInformation.ts';

function bullets(help) {
  assert.equal(help.blocks[0].type, 'section');
  return help.blocks[0].bullets;
}

test('theme, timeout and access help display one bullet per rule', () => {
  assert.deepEqual(bullets(settingsHelp.appearance), [
    'System follows the device appearance.',
    'Light and Dark keep the chosen theme when your device appearance changes.',
  ]);
  assert.deepEqual(bullets(settingsHelp.timeout), [
    'This applies only to this device.',
    'Activity keeps your session open when it can be renewed.',
  ]);
  assert.deepEqual(bullets(settingsHelp.access), [
    'Grant only the permissions the integration needs.',
    'Copy a new secret when it appears.',
    'You cannot view it again later.',
  ]);
});

test('settings help preserves explicit points, rather than dividing prose by punctuation', () => {
  const points = ['Use e.g. a portable device.', 'Confirm your choice before saving.'];
  assert.deepEqual(bullets(settingHelp('Example', 'Intro', points)), points);
  assert.equal(settingHelp('Example', 'Intro').blocks, undefined);
});

test('choice labels and field limits keep separate bullets', () => {
  assert.deepEqual(bullets(fieldHelp({
    key: 'test', label: 'Example', description: 'Choose an option.', kind: 'choice',
    choices: [{ value: 1, label: 'One' }, { value: 2, label: 'Two' }],
    min: 1, max: 2, readOnly: true,
  })), ['One', 'Two', 'Minimum: 1', 'Maximum: 2', 'This value is shown for reference and cannot be changed here.']);
});
