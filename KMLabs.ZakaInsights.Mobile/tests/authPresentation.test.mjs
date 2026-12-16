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

test('biometric copy names the device capability and explains password-free sign-ins', () => {
  const source = readProjectFile('../src/features/auth/presentation/components/BiometricSignInToggle.tsx');
  assert.match(source, /device’s \$\{label\} instead of typing your password on future sign-ins/);
  assert.match(source, /Sign in with your password once to set it up/);
  assert.doesNotMatch(source, /for the next launch/);
});

test('auth links are visible, disable during a busy flow, and keep their existing destinations', () => {
  const login = readProjectFile('../src/features/auth/presentation/screens/LoginView.tsx');
  const register = readProjectFile('../src/features/auth/presentation/screens/RegisterView.tsx');
  const link = readProjectFile('../src/shared/components/TextLink.tsx');
  const prompt = readProjectFile('../src/features/auth/presentation/components/AuthLinkPrompt.tsx');
  const button = readProjectFile('../src/shared/components/ActionButton.tsx');
  assert.match(login, /<TextLink label="Forgot password\?" disabled=\{busy\} onPress=\{viewModel.goToForgotPassword\}/);
  assert.match(login, /<AuthLinkPrompt prompt="New to ZakaInsights\?" label="Create an account" disabled=\{busy\} onPress=\{viewModel.goToRegister\}/);
  assert.match(register, /<AuthLinkPrompt prompt="Already have an account\?" label="Sign in" disabled=\{busy\} onPress=\{viewModel.goToLogin\}/);
  assert.match(link, /accessibilityRole="link" accessibilityState=\{\{ disabled \}\} disabled=\{disabled\}/);
  assert.match(link, /typography.interactiveText/);
  assert.match(link, /minHeight: 44/);
  assert.match(prompt, /flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center'/);
  assert.match(button, /variant === 'text' && typography.interactiveText/);
});

test('the Mobile Google flag gates both buttons and the sign-in divider, not password forms', () => {
  for (const screen of ['LoginView', 'RegisterView']) {
    const source = readProjectFile(`../src/features/auth/presentation/screens/${screen}.tsx`);
    assert.match(source, /const googleEnabled = useGoogleAuthAvailability\(\)/);
    assert.match(source, /if \(!googleEnabled \|\| googleActive.current/);
    const googleSection = source.match(/\{googleEnabled \? \(([\s\S]*?)\n        \) : null\}/)?.[1];
    assert.ok(googleSection?.includes('label="Continue with Google"'), screen);
    assert.doesNotMatch(googleSection, /<TextField\b/);
    if (screen === 'LoginView') {
      assert.ok(googleSection.includes('style={local.divider}'));
    }
  }
});
