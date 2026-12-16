import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';

const read = (path) => readFileSync(new URL(path, import.meta.url), 'utf8');

test('privacy policy has a version, last-updated date and non-acceptance registration disclosure', () => {
  const policy = JSON.parse(read('../src/shared/privacy/privacyPolicy.json'));
  assert.ok(Number.isInteger(policy.version) && policy.version > 0);
  const date = new Date(policy.lastUpdated);
  assert.equal(date.toISOString().slice(0, 10), policy.lastUpdated);
  assert.equal(date.toLocaleDateString('en-GB', { dateStyle: 'long', timeZone: 'UTC' }), policy.lastUpdatedLabel);
  assert.doesNotMatch(policy.registrationDisclosure, /agree|accept|consent/i);
  const protection = policy.sections.find(({ title }) => title === 'How we protect stored information');
  assert.match(protection.body, /encryption at rest/i);
  assert.doesNotMatch(protection.body, /administrators|approval|decryption keys|configured|database fields/i);
  assert.ok(policy.sections.every(({ title, body }) => title.trim() && body.trim()));
  assert.equal(new Set(policy.sections.map(({ title }) => title)).size, policy.sections.length);
});

test('both mobile entry points use the same informational policy and registration keeps its existing submit action', () => {
  const register = read('../src/features/auth/presentation/screens/RegisterView.tsx');
  const about = read('../src/features/about/presentation/AboutView.tsx');
  const link = read('../src/shared/privacy/PrivacyPolicyLink.tsx');
  assert.match(register, /<PrivacyPolicyLink registration \/>/);
  assert.match(register, /onPress=\{\(\) => \{ void submit\(\); \}\}/);
  assert.doesNotMatch(register, /By creating an account, you agree/);
  assert.match(about, /<PrivacyPolicyLink \/>/);
  assert.match(link, /registration \? \(\s*<Text[\s\S]*\{policy\.registrationDisclosure\}.*\n\s*<Text accessibilityRole="link" onPress=\{open\}/);
  assert.match(link, /: \(\s*<MenuRow icon="lock" label=\{policy\.title\} onPress=\{open\} \/>/);
  assert.match(link, /function open\(\) \{[\s\S]*setVisible\(true\)/);
  assert.match(link, /<BottomSheet\s+visible=\{visible\}[\s\S]*onClose=\{\(\) => setVisible\(false\)\}/);
  assert.match(link, /policy\.sections\.map/);
});
