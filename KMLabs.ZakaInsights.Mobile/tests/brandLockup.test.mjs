import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

const load = (path) => readFile(new URL('../src/' + path, import.meta.url), 'utf8');

test('the brand pairs the unchanged icon and name with aligned horizontal and stacked layouts', async () => {
  const lockup = await load('shared/components/BrandLockup.tsx');
  assert.match(lockup, /source=\{require\('\.\.\/\.\.\/\.\.\/assets\/splash-icon\.png'\)\}/);
  assert.match(lockup, /lockup: \{ flexDirection: 'row', alignItems: 'center'/);
  assert.match(lockup, /stacked: \{ flexDirection: 'column'/);
  assert.match(lockup, /stackedName: \{ .*textAlign: 'center'/);
  assert.match(lockup, /name: \{ .*flexShrink: 1/);
});

test('Welcome and startup share the lockup without changing auth actions or Home branding', async () => {
  const brand = await load('features/auth/presentation/components/StartupBrand.tsx');
  assert.match(brand, /if \(compact\) \{\s*return <BrandLockup markSize=\{44\}/);
  assert.match(brand, /<BrandLockup markSize=\{108\} stacked/);
  const welcome = await load('features/auth/presentation/screens/WelcomeView.tsx');
  assert.match(welcome, /<StartupBrand colors=\{colors\} compact/);
  assert.match(welcome, /onPress=\{viewModel.goToRegister\}/);
  assert.match(welcome, /onPress=\{viewModel.goToLogin\}/);
  for (const file of ['features/auth/presentation/components/IntroHeader.tsx',
    'features/auth/presentation/components/LoginHeader.tsx', 'features/home/presentation/HomeDashboardHeader.tsx']) {
    assert.match(await load(file), /<BrandLockup/, file);
  }
});
