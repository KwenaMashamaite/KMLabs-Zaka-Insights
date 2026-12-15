import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';

function readProjectFile(path) {
  return readFileSync(new URL(path, import.meta.url), 'utf8');
}

test('sign-in, registration and password recovery prompt for the user’s email', () => {
  for (const screen of ['LoginView', 'RegisterView', 'ForgotPasswordView']) {
    const source = readProjectFile(`../src/features/auth/presentation/screens/${screen}.tsx`);
    const fields = [...source.matchAll(/<TextField\b([\s\S]*?)\/>/g)].map((match) => match[1]);
    const emailField = fields.find((field) => field.includes('label="Email"'));
    assert.ok(emailField?.includes('placeholder="Your email"'), screen);
  }
});

test('biometric sign-in uses the controlled shared toggle', () => {
  const source = readProjectFile('../src/features/auth/presentation/components/BiometricSignInToggle.tsx');
  assert.match(source, /<Toggle\b[\s\S]*disabled=\{disabled\}[\s\S]*onValueChange=\{onToggle\}[\s\S]*value=\{selected\}/);
});

test('the Android native build enables automatic system appearance', () => {
  const { expo } = JSON.parse(readProjectFile('../app.json'));
  const { dependencies } = JSON.parse(readProjectFile('../package.json'));
  const { packages } = JSON.parse(readProjectFile('../package-lock.json'));

  assert.equal(expo.android.userInterfaceStyle ?? expo.userInterfaceStyle, 'automatic');
  assert.ok(dependencies['expo-system-ui'], 'Android requires Expo SystemUI to apply this setting');
  assert.equal(packages[''].dependencies['expo-system-ui'], dependencies['expo-system-ui']);
  assert.ok(packages['node_modules/expo-system-ui']);
});
